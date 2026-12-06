using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FleetDuel.Core;

namespace FleetDuel.Application
{
    /// <summary>
    /// An online match as seen by the UI: same <see cref="IMatchSession"/> contract as the bot session, but the
    /// referee is the Cloud Code module. The server's caller-specific view is the single source of truth; this class
    /// turns it into <see cref="MatchView"/> updates and <see cref="ShotEvent"/>s, polls for the opponent's moves,
    /// retries lost requests safely (shots carry a client id, so a retry can never fire twice) and keeps going
    /// through network trouble, flagging <see cref="MatchView.IsReconnecting"/> instead of freezing.
    /// </summary>
    public sealed class OnlineMatchSession : IMatchSession
    {
        private const int Attempts = 3;

        private readonly IMatchGateway _gateway;
        private readonly Func<int, CancellationToken, Task> _delay;
        private readonly CancellationTokenSource _cancellation = new CancellationTokenSource();
        private readonly int _pollMs;
        private readonly int _retryMs;

        private int _lastSeq = -1;
        private int _lastVersion = -1;
        private bool _busy;
        private bool _disposed;

        public OnlineMatchSession(
            IMatchGateway gateway,
            string matchId,
            RulesSettings rules,
            string opponentName,
            Func<int, CancellationToken, Task> delay = null,
            int pollMs = 2000,
            int retryMs = 800)
        {
            _gateway = gateway ?? throw new ArgumentNullException(nameof(gateway));
            MatchId = matchId;
            _delay = delay ?? ((ms, token) => Task.Delay(ms, token));
            _pollMs = pollMs;
            _retryMs = retryMs;
            View = new MatchView(rules ?? RulesSettings.Default, opponentName);
        }

        public event Action<MatchView> StateChanged;
        public event Action<ShotEvent> ShotResolved;
        public event Action<string> Error;

        public string MatchId { get; }
        public MatchView View { get; }

        /// <summary>True once the server reports the match no longer exists for this player.</summary>
        public bool Gone { get; private set; }

        /// <summary>Server error code of the last failed <see cref="CreateAsync"/>/<see cref="ResumeAsync"/> (null when none).</summary>
        public static string LastOpenError { get; private set; }

        /// <summary>Completes when the background polling stops (tests).</summary>
        public Task PollTask { get; private set; } = Task.CompletedTask;

        // ---------- opening ----------

        /// <summary>Creates (or joins) the match for a full lobby and starts polling. Null when the server refuses.</summary>
        public static async Task<OnlineMatchSession> CreateAsync(
            IMatchGateway gateway, string lobbyId, RulesSettings rules, string opponentName,
            Func<int, CancellationToken, Task> delay = null, int pollMs = 2000, int retryMs = 800, string playerName = null)
        {
            OnlineMatchResponse response = await CallWithRetryAsync(() => gateway.CreateMatchAsync(lobbyId, playerName), delay, retryMs, CancellationToken.None);
            return Open(gateway, response, rules, opponentName, delay, pollMs, retryMs);
        }

        /// <summary>Re-opens an existing match (resume after restart). Null when it no longer exists.</summary>
        public static async Task<OnlineMatchSession> ResumeAsync(
            IMatchGateway gateway, string matchId, RulesSettings rules, string opponentName,
            Func<int, CancellationToken, Task> delay = null, int pollMs = 2000, int retryMs = 800)
        {
            OnlineMatchResponse response = await CallWithRetryAsync(() => gateway.GetMatchViewAsync(matchId), delay, retryMs, CancellationToken.None);
            return Open(gateway, response, rules, opponentName, delay, pollMs, retryMs);
        }

        private static OnlineMatchSession Open(
            IMatchGateway gateway, OnlineMatchResponse response, RulesSettings rules, string opponentName,
            Func<int, CancellationToken, Task> delay, int pollMs, int retryMs)
        {
            LastOpenError = response?.Error;
            if (response == null || response.Error != null || response.View == null)
            {
                return null;
            }

            var session = new OnlineMatchSession(gateway, response.View.MatchId, rules, opponentName, delay, pollMs, retryMs);
            session.ApplyView(response.View, silent: true);
            session.PollTask = session.PollLoopAsync(session._cancellation.Token);
            return session;
        }

        // ---------- IMatchSession ----------

        public async Task<bool> SubmitFleetAsync(FleetLayout layout)
        {
            if (layout == null || View.Phase != MatchPhase.Placement || _busy)
            {
                return false;
            }

            _busy = true;
            try
            {
                List<OnlineShip> ships = layout.Ships.Select(s => new OnlineShip
                {
                    Type = s.Type.Id,
                    X = s.Origin.X,
                    Y = s.Origin.Y,
                    Vertical = s.Orientation == Orientation.Vertical
                }).ToList();

                OnlineMatchResponse response = await CallWithRetryAsync(() => _gateway.SubmitFleetAsync(MatchId, ships), _delay, _retryMs, _cancellation.Token);
                return HandleResponse(response);
            }
            finally
            {
                _busy = false;
            }
        }

        public async Task<bool> FireAsync(Coord target)
        {
            if (View.Phase != MatchPhase.Battle || !View.IsMyTurn || _busy || !View.EnemyGrid.CanTarget(target))
            {
                return false;
            }

            _busy = true;
            try
            {
                // One id for every retry of this shot: the server applies it at most once.
                string shotId = Guid.NewGuid().ToString("N");
                OnlineMatchResponse response = await CallWithRetryAsync(
                    () => _gateway.FireAsync(MatchId, target.X, target.Y, shotId), _delay, _retryMs, _cancellation.Token);
                return HandleResponse(response);
            }
            finally
            {
                _busy = false;
            }
        }

        public async Task ForfeitAsync()
        {
            if (View.Phase == MatchPhase.Finished)
            {
                return;
            }

            try
            {
                OnlineMatchResponse response = await CallWithRetryAsync(() => _gateway.ForfeitAsync(MatchId), _delay, _retryMs, _cancellation.Token);
                HandleResponse(response);
            }
            catch (OperationCanceledException)
            {
                // Session already closed.
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _cancellation.Cancel();
            StateChanged = null;
            ShotResolved = null;
            Error = null;
        }

        // ---------- plumbing ----------

        /// <summary>Applies a server answer. True when the request was accepted.</summary>
        private bool HandleResponse(OnlineMatchResponse response)
        {
            if (response == null)
            {
                RaiseError(OnlineErrors.ToMessage(OnlineErrors.Unavailable));
                return false;
            }

            // Even a rejection carries the up-to-date view (e.g. the turn moved on): resync first.
            if (response.View != null)
            {
                ApplyView(response.View, silent: false);
            }

            if (response.Error == null)
            {
                return true;
            }

            if (response.Error != OnlineErrors.AlreadyShot && response.Error != OnlineErrors.NotYourTurn)
            {
                RaiseError(OnlineErrors.ToMessage(response.Error));
            }

            return false;
        }

        private static async Task<OnlineMatchResponse> CallWithRetryAsync(
            Func<Task<OnlineMatchResponse>> call, Func<int, CancellationToken, Task> delay, int retryMs, CancellationToken token)
        {
            delay = delay ?? ((ms, t) => Task.Delay(ms, t));
            GatewayException last = null;
            for (int attempt = 0; attempt < Attempts; attempt++)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    return await call();
                }
                catch (GatewayException exception)
                {
                    last = exception;
                    if (attempt < Attempts - 1)
                    {
                        await delay(retryMs, token);
                    }
                }
            }

            return new OnlineMatchResponse { Error = OnlineErrors.Unavailable, Detail = last?.Message };
        }

        private async Task PollLoopAsync(CancellationToken token)
        {
            int failures = 0;
            try
            {
                while (!token.IsCancellationRequested && View.Phase != MatchPhase.Finished)
                {
                    // On my own turn nothing is expected except a forfeit or timeout, so poll more lazily.
                    await _delay(View.Phase == MatchPhase.Battle && View.IsMyTurn ? _pollMs * 3 / 2 : _pollMs, token);
                    if (_busy || token.IsCancellationRequested)
                    {
                        continue;
                    }

                    try
                    {
                        OnlineMatchResponse response = await _gateway.GetMatchViewAsync(MatchId);
                        failures = 0;
                        SetReconnecting(false);
                        if (response.Error == OnlineErrors.NotFound || response.Error == OnlineErrors.NotParticipant)
                        {
                            Gone = true;
                            RaiseError(OnlineErrors.ToMessage(response.Error));
                            return;
                        }

                        if (response.View != null && !_busy)
                        {
                            ApplyView(response.View, silent: false);
                        }
                    }
                    catch (GatewayException)
                    {
                        failures++;
                        if (failures >= 2)
                        {
                            SetReconnecting(true);
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Closed.
            }
        }

        private void SetReconnecting(bool value)
        {
            if (View.IsReconnecting == value || _disposed)
            {
                return;
            }

            View.IsReconnecting = value;
            StateChanged?.Invoke(View);
        }

        private void RaiseError(string message)
        {
            if (!_disposed)
            {
                Error?.Invoke(message);
            }
        }

        /// <summary>Folds a server view into <see cref="View"/>, raising one <see cref="ShotEvent"/> per new shot.</summary>
        private void ApplyView(OnlineMatchView v, bool silent)
        {
            if (v.Version < _lastVersion)
            {
                return; // an older answer overtaken by a newer one
            }

            bool changed = v.Version != _lastVersion || View.IsReconnecting;
            _lastVersion = v.Version;
            View.IsReconnecting = false;

            if (!changed && !silent)
            {
                return;
            }

            int gridSize = View.Rules.GridSize;
            if (View.MyFleet == null && v.MyFleet != null && v.MyFleet.Count > 0)
            {
                View.MyFleet = new FleetLayout(v.MyFleet.Select(ToShip));
            }

            foreach (OnlineShot shot in v.Shots.Where(s => s.Seq > _lastSeq).OrderBy(s => s.Seq))
            {
                _lastSeq = shot.Seq;
                ShotResult result = ToResult(shot, gridSize);
                (shot.ByMe ? View.EnemyGrid : View.MyGrid).Apply(result);
                if (!silent)
                {
                    ShotResolved?.Invoke(new ShotEvent(shot.ByMe, result));
                }
            }

            DateTime now = DateTime.UtcNow;
            TimeSpan clockOffset = TimeSpan.Zero;
            if (TryParse(v.ServerNowUtc, out DateTime serverNow))
            {
                clockOffset = now - serverNow; // add to server timestamps to express them in local time
            }

            if (!string.IsNullOrEmpty(v.OpponentName))
            {
                View.OpponentName = v.OpponentName;
            }

            View.IsMyTurn = v.Phase == "Battle" && v.YourTurn;
            View.TurnDeadlineUtc = TryParse(v.DeadlineUtc, out DateTime deadline) && v.Phase != "Finished" ? deadline + clockOffset : (DateTime?)null;
            if (TryParse(v.BattleStartedUtc, out DateTime started))
            {
                View.BattleStartedUtc = started + clockOffset;
            }

            switch (v.Phase)
            {
                case "Battle":
                    View.Phase = MatchPhase.Battle;
                    break;
                case "Finished":
                    View.Phase = MatchPhase.Finished;
                    View.IsMyTurn = false;
                    View.Result = v.Winner == "You" ? MatchResult.Won : MatchResult.Lost;
                    View.EndReason = ToReason(v.EndReason);
                    View.FinishedUtc = TryParse(v.FinishedUtc, out DateTime finished) ? finished + clockOffset : now;
                    break;
                default:
                    View.Phase = v.YouReady ? MatchPhase.WaitingForOpponent : MatchPhase.Placement;
                    break;
            }

            StateChanged?.Invoke(View);
        }

        private static Ship ToShip(OnlineShip dto)
        {
            ShipType type = ShipType.FindDefault(dto.Type) ?? throw new InvalidOperationException("Unknown ship type " + dto.Type);
            return new Ship(type, new Coord(dto.X, dto.Y), dto.Vertical ? Orientation.Vertical : Orientation.Horizontal);
        }

        private static ShotResult ToResult(OnlineShot shot, int gridSize)
        {
            var target = new Coord(shot.X, shot.Y);
            switch (shot.Result)
            {
                case "Hit":
                    return ShotResult.Hit(target);
                case "Sunk":
                    Ship ship = ToShip(shot.SunkShip);
                    return ShotResult.Sunk(target, ship, ship.GetSurroundingCells(gridSize));
                default:
                    return ShotResult.Miss(target);
            }
        }

        private static MatchEndReason ToReason(string reason)
        {
            switch (reason)
            {
                case "Forfeit":
                    return MatchEndReason.Forfeit;
                case "Timeout":
                    return MatchEndReason.Timeout;
                default:
                    return MatchEndReason.FleetDestroyed;
            }
        }

        private static bool TryParse(string text, out DateTime value) =>
            DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out value);
    }
}
