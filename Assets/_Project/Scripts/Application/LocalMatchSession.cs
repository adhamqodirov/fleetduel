using System;
using System.Threading;
using System.Threading.Tasks;
using FleetDuel.Core;
using FleetDuel.Core.Bot;

namespace FleetDuel.Application
{
    /// <summary>Offline match against a bot. Runs the Core rules in-process. The local player is player 0.</summary>
    public sealed class LocalMatchSession : IMatchSession
    {
        private const int Me = 0;
        private const int Bot = 1;

        private readonly Random _random;
        private readonly IBotStrategy _bot;
        private readonly Func<int, CancellationToken, Task> _delay;
        private readonly int _minThinkMs;
        private readonly int _maxThinkMs;
        private readonly CancellationTokenSource _cancellation = new CancellationTokenSource();

        private MatchRules _match;
        private bool _botTurnRunning;
        private volatile bool _paused;

        /// <param name="delay">Waits the given milliseconds; tests pass an instant delay.</param>
        public LocalMatchSession(
            RulesSettings rules,
            BotDifficulty difficulty,
            int seed,
            Func<int, CancellationToken, Task> delay = null,
            int minThinkMs = 600,
            int maxThinkMs = 1000)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            _random = new Random(seed);
            _bot = BotStrategyFactory.Create(difficulty, new Random(_random.Next()));
            _delay = delay ?? ((ms, token) => Task.Delay(ms, token));
            _minThinkMs = minThinkMs;
            _maxThinkMs = Math.Max(minThinkMs, maxThinkMs);
            Difficulty = difficulty;
            View = new MatchView(rules, difficulty == BotDifficulty.Easy ? "Rookie Bot" : "Admiral Bot");
        }

        public event Action<MatchView> StateChanged;
        public event Action<ShotEvent> ShotResolved;
        public event Action<string> Error;

        public MatchView View { get; }
        public BotDifficulty Difficulty { get; }

        public bool IsPaused => _paused;

        /// <summary>Holds the bot (bot mode only has a pause menu). The player cannot fire while paused either.</summary>
        public void SetPaused(bool paused) => _paused = paused;

        /// <summary>Completes when the current bot turn sequence has finished (for tests).</summary>
        public Task BotTurnTask { get; private set; } = Task.CompletedTask;

        public Task<bool> SubmitFleetAsync(FleetLayout layout)
        {
            if (View.Phase != MatchPhase.Placement || layout == null || !PlacementValidator.IsValid(View.Rules, layout))
            {
                return Task.FromResult(false);
            }

            RulesSettings rules = View.Rules;
            var myBoard = new Board(rules, layout);
            var botBoard = new Board(rules, RandomFleetGenerator.Generate(rules, _random));
            int first = _random.Next(2);
            _match = new MatchRules(rules, myBoard, botBoard, first);

            View.MyFleet = layout;
            View.Phase = MatchPhase.Battle;
            View.IsMyTurn = first == Me;
            View.BattleStartedUtc = DateTime.UtcNow;
            RaiseStateChanged();

            if (first == Bot)
            {
                StartBotTurn();
            }

            return Task.FromResult(true);
        }

        public Task<bool> FireAsync(Coord target)
        {
            if (_match == null || _match.IsFinished || _match.CurrentPlayer != Me || _botTurnRunning || _paused)
            {
                return Task.FromResult(false);
            }

            ShotOutcome outcome = _match.Fire(Me, target);
            if (outcome.IsRejected || !outcome.Result.IsNewShot)
            {
                return Task.FromResult(false);
            }

            Apply(outcome, byMe: true);
            if (!_match.IsFinished && _match.CurrentPlayer == Bot)
            {
                StartBotTurn();
            }

            return Task.FromResult(true);
        }

        public Task ForfeitAsync()
        {
            if (_match != null && !_match.IsFinished)
            {
                _match.Forfeit(Me);
                Finish(MatchEndReason.Forfeit);
            }
            else if (_match == null && View.Phase != MatchPhase.Finished)
            {
                View.Result = MatchResult.Lost;
                View.EndReason = MatchEndReason.Forfeit;
                View.Phase = MatchPhase.Finished;
                View.FinishedUtc = DateTime.UtcNow;
                RaiseStateChanged();
            }

            _cancellation.Cancel();
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            _cancellation.Cancel();
            _cancellation.Dispose();
            StateChanged = null;
            ShotResolved = null;
            Error = null;
        }

        private void StartBotTurn()
        {
            _botTurnRunning = true;
            View.IsMyTurn = false;
            BotTurnTask = RunBotTurnsAsync(_cancellation.Token);
        }

        private async Task RunBotTurnsAsync(CancellationToken token)
        {
            try
            {
                while (!_match.IsFinished && _match.CurrentPlayer == Bot)
                {
                    await _delay(_random.Next(_minThinkMs, _maxThinkMs + 1), token);
                    while (_paused && !token.IsCancellationRequested)
                    {
                        await _delay(100, token);
                    }

                    if (token.IsCancellationRequested)
                    {
                        return;
                    }

                    Coord target = _bot.ChooseTarget(View.MyGrid);
                    ShotOutcome outcome = _match.Fire(Bot, target);
                    if (outcome.IsRejected || !outcome.Result.IsNewShot)
                    {
                        throw new InvalidOperationException($"Bot produced an invalid shot at {target}.");
                    }

                    _botTurnRunning = !_match.IsFinished && _match.CurrentPlayer == Bot;
                    Apply(outcome, byMe: false);
                }
            }
            catch (OperationCanceledException)
            {
                // Session closed while the bot was thinking.
            }
            catch (Exception exception)
            {
                Error?.Invoke(exception.Message);
            }
            finally
            {
                _botTurnRunning = false;
            }
        }

        private void Apply(ShotOutcome outcome, bool byMe)
        {
            ShotKnowledge grid = byMe ? View.EnemyGrid : View.MyGrid;
            grid.Apply(outcome.Result);

            if (_match.IsFinished)
            {
                ShotResolved?.Invoke(new ShotEvent(byMe, outcome.Result));
                Finish(MatchEndReason.FleetDestroyed);
                return;
            }

            View.IsMyTurn = _match.CurrentPlayer == Me;
            ShotResolved?.Invoke(new ShotEvent(byMe, outcome.Result));
            RaiseStateChanged();
        }

        private void Finish(MatchEndReason reason)
        {
            View.Phase = MatchPhase.Finished;
            View.IsMyTurn = false;
            View.Result = _match.Winner == Me ? MatchResult.Won : MatchResult.Lost;
            View.EndReason = reason;
            View.FinishedUtc = DateTime.UtcNow;
            RaiseStateChanged();
        }

        private void RaiseStateChanged() => StateChanged?.Invoke(View);
    }
}
