using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FleetDuel.Core;
using Newtonsoft.Json;

namespace FleetDuel.CloudCode.Matches
{
    /// <summary>
    /// The referee. Pure game logic over <see cref="IMatchStore"/>: no Cloud Code types, so it is fully unit-tested.
    /// Every call is "load, apply lapsed timeouts, mutate, save with the concurrency token" and retries when another
    /// request won the race. Match state is stored as fleets + an event log and the live <see cref="MatchRules"/> is
    /// rebuilt by replaying it, so the shared Core stays the single source of truth for the rules.
    /// </summary>
    public sealed class MatchService
    {
        public const int TurnSeconds = 30;
        public const int PlacementSeconds = 120;
        public const int MaxTimeouts = 3;
        private const int MaxAttempts = 6;

        private readonly IMatchStore _store;
        private readonly ILobbyDirectory _lobbies;
        private readonly IClock _clock;
        private readonly IRandomSource _random;
        private readonly RulesSettings _rules;

        public MatchService(IMatchStore store, ILobbyDirectory lobbies, IClock clock, IRandomSource random, RulesSettings rules = null)
        {
            _store = store;
            _lobbies = lobbies;
            _clock = clock;
            _random = random;
            _rules = rules ?? RulesSettings.Default;
        }

        // ---------- endpoints ----------

        public async Task<MatchResponse> CreateMatchAsync(string playerId, string lobbyId, string playerName = null)
        {
            if (string.IsNullOrWhiteSpace(playerId) || string.IsNullOrWhiteSpace(lobbyId))
            {
                return MatchResponse.Fail(MatchErrors.BadRequest);
            }

            // Idempotent: both players call this once the lobby is full; the second call just reads.
            LoadedMatch existing = await _store.LoadAsync(lobbyId);
            if (existing != null)
            {
                return await UpdateAsync(playerId, lobbyId, NameSetter(playerName));
            }

            IReadOnlyList<string> members = await _lobbies.GetPlayerIdsAsync(lobbyId);
            if (members == null)
            {
                return MatchResponse.Fail(MatchErrors.NotFound);
            }

            if (!members.Contains(playerId))
            {
                return MatchResponse.Fail(MatchErrors.NotParticipant);
            }

            if (members.Count != 2 || members[0] == members[1])
            {
                return MatchResponse.Fail(MatchErrors.LobbyNotReady);
            }

            DateTime now = _clock.UtcNow;
            int first = _random.NextCoinFlip();
            var state = new MatchState
            {
                Id = lobbyId,
                Players = new[] { members[0], members[1] },
                FirstPlayer = first,
                Current = first,
                CreatedUtc = now,
                DeadlineUtc = now.AddSeconds(PlacementSeconds)
            };

            // If both players race to create the match, exactly one write wins; the loser falls through to a read.
            await _store.SaveAsync(state, null);
            return await UpdateAsync(playerId, lobbyId, NameSetter(playerName));
        }

        /// <summary>Maximum length of a display name (the client enforces the same limit).</summary>
        public const int MaxNameLength = 16;

        /// <summary>Trims, strips control characters and markup brackets, and caps the length. Null when nothing is left.</summary>
        public static string SanitizeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            var chars = name.Where(c => !char.IsControl(c) && c != '<' && c != '>').ToArray();
            string cleaned = new string(chars).Trim();
            if (cleaned.Length > MaxNameLength)
            {
                cleaned = cleaned.Substring(0, MaxNameLength).TrimEnd();
            }

            return cleaned.Length == 0 ? null : cleaned;
        }

        // The first non-empty name a player sends is kept for the whole match (opponents cannot be renamed mid-game).
        private static Mutation NameSetter(string playerName)
        {
            string name = SanitizeName(playerName);
            return (state, me, now) =>
            {
                if (name != null && string.IsNullOrEmpty(state.Names[me]))
                {
                    state.Names[me] = name;
                }

                return null;
            };
        }

        public Task<MatchResponse> GetMatchViewAsync(string playerId, string matchId) => UpdateAsync(playerId, matchId, null);

        /// <summary>Applies any expired turn. The lazy timeout also runs inside every other call, so this is just a "poke".</summary>
        public Task<MatchResponse> ClaimTimeoutAsync(string playerId, string matchId) => UpdateAsync(playerId, matchId, null);

        public Task<MatchResponse> SubmitFleetAsync(string playerId, string matchId, IList<ShipDto> ships)
        {
            return UpdateAsync(playerId, matchId, (state, me, now) =>
            {
                if (state.Fleets[me] != null)
                {
                    return null; // already submitted: idempotent
                }

                if (state.Phase != PhaseNames.Placement)
                {
                    return MatchErrors.WrongPhase;
                }

                if (!TryBuildLayout(ships, out FleetLayout layout) || PlacementValidator.Validate(_rules, layout).Count > 0)
                {
                    return MatchErrors.InvalidFleet;
                }

                state.Fleets[me] = layout.Ships.Select(ToDto).ToList();
                if (state.Fleets[0] != null && state.Fleets[1] != null)
                {
                    state.Phase = PhaseNames.Battle;
                    state.BattleStartedUtc = now;
                    state.Current = state.FirstPlayer;
                    state.DeadlineUtc = now.AddSeconds(TurnSeconds);
                }

                return null;
            });
        }

        public Task<MatchResponse> FireAsync(string playerId, string matchId, int x, int y, string clientShotId)
        {
            if (string.IsNullOrWhiteSpace(clientShotId) || clientShotId.Length > 64)
            {
                return Task.FromResult(MatchResponse.Fail(MatchErrors.BadRequest));
            }

            return UpdateAsync(playerId, matchId, (state, me, now) =>
            {
                // A retry of a shot we already applied must succeed even though the turn may have moved on.
                if (state.Events.Any(e => e.Kind == "Shot" && e.Player == me && e.ClientShotId == clientShotId))
                {
                    return null;
                }

                if (state.Phase != PhaseNames.Battle)
                {
                    return MatchErrors.WrongPhase;
                }

                if (state.Current != me)
                {
                    return MatchErrors.NotYourTurn;
                }

                var target = new Coord(x, y);
                if (!target.IsInside(_rules.GridSize))
                {
                    return MatchErrors.BadRequest;
                }

                MatchRules rules = BuildRules(state);
                ShotOutcome outcome = rules.Fire(me, target);
                if (outcome.IsRejected)
                {
                    return outcome.Error == FireError.NotYourTurn ? MatchErrors.NotYourTurn : MatchErrors.WrongPhase;
                }

                ShotResult result = outcome.Result;
                if (result.Kind == ShotResultKind.AlreadyShot)
                {
                    return MatchErrors.AlreadyShot;
                }

                if (!result.IsNewShot)
                {
                    return MatchErrors.BadRequest;
                }

                state.Events.Add(new MatchEvent
                {
                    Seq = state.Events.Count,
                    Kind = "Shot",
                    Player = me,
                    X = x,
                    Y = y,
                    Result = result.Kind.ToString(),
                    SunkShip = result.SunkShip != null ? ToDto(result.SunkShip) : null,
                    ClientShotId = clientShotId,
                    AtUtc = now
                });
                state.Timeouts[me] = 0;
                state.Current = rules.CurrentPlayer;
                state.DeadlineUtc = now.AddSeconds(TurnSeconds);

                if (rules.IsFinished)
                {
                    Finish(state, rules.Winner, "Destroyed", now);
                }

                return null;
            });
        }

        public Task<MatchResponse> ForfeitAsync(string playerId, string matchId)
        {
            return UpdateAsync(playerId, matchId, (state, me, now) =>
            {
                if (state.Phase != PhaseNames.Finished)
                {
                    Finish(state, MatchRules.Opponent(me), "Forfeit", now);
                }

                return null;
            });
        }

        // ---------- plumbing ----------

        /// <summary>Returns an error code (or null). The mutation may change the state; changes are detected and saved.</summary>
        private delegate string Mutation(MatchState state, int me, DateTime now);

        private async Task<MatchResponse> UpdateAsync(string playerId, string matchId, Mutation mutate)
        {
            if (string.IsNullOrWhiteSpace(playerId) || string.IsNullOrWhiteSpace(matchId))
            {
                return MatchResponse.Fail(MatchErrors.BadRequest);
            }

            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                LoadedMatch loaded = await _store.LoadAsync(matchId);
                if (loaded == null)
                {
                    return MatchResponse.Fail(MatchErrors.NotFound);
                }

                MatchState state = loaded.State;
                int me = Array.IndexOf(state.Players, playerId);
                if (me < 0)
                {
                    return MatchResponse.Fail(MatchErrors.NotParticipant);
                }

                DateTime now = _clock.UtcNow;
                string before = JsonConvert.SerializeObject(state);

                ApplyTimeouts(state, now);
                string error = mutate?.Invoke(state, me, now);

                if (JsonConvert.SerializeObject(state) != before)
                {
                    state.Version++;
                    if (!await _store.SaveAsync(state, loaded.ConcurrencyToken))
                    {
                        continue; // someone else wrote first: reload and redo
                    }
                }

                return new MatchResponse { Error = error, View = BuildView(state, me, now) };
            }

            return MatchResponse.Fail(MatchErrors.Conflict);
        }

        private void ApplyTimeouts(MatchState state, DateTime now)
        {
            if (state.Phase == PhaseNames.Finished || state.DeadlineUtc == null || now <= state.DeadlineUtc.Value)
            {
                return;
            }

            if (state.Phase == PhaseNames.Placement)
            {
                bool ready0 = state.Fleets[0] != null, ready1 = state.Fleets[1] != null;
                int winner = ready0 && !ready1 ? 0 : ready1 && !ready0 ? 1 : -1;
                Finish(state, winner, "Timeout", state.DeadlineUtc.Value);
                return;
            }

            MatchRules rules = BuildRules(state);
            while (!rules.IsFinished && state.DeadlineUtc != null && now > state.DeadlineUtc.Value)
            {
                int lapsed = rules.CurrentPlayer;
                DateTime at = state.DeadlineUtc.Value;
                state.Events.Add(new MatchEvent { Seq = state.Events.Count, Kind = "Timeout", Player = lapsed, AtUtc = at });
                state.Timeouts[lapsed]++;
                if (state.Timeouts[lapsed] >= MaxTimeouts)
                {
                    Finish(state, MatchRules.Opponent(lapsed), "Timeout", at);
                    return;
                }

                rules.PassTurn();
                state.Current = rules.CurrentPlayer;
                state.DeadlineUtc = at.AddSeconds(TurnSeconds);
            }
        }

        private static void Finish(MatchState state, int winner, string reason, DateTime at)
        {
            state.Phase = PhaseNames.Finished;
            state.Winner = winner;
            state.EndReason = reason;
            state.FinishedUtc = at;
            state.DeadlineUtc = null;
        }

        private MatchRules BuildRules(MatchState state)
        {
            TryBuildLayout(state.Fleets[0], out FleetLayout layout0);
            TryBuildLayout(state.Fleets[1], out FleetLayout layout1);
            var rules = new MatchRules(_rules, new Board(_rules, layout0), new Board(_rules, layout1), state.FirstPlayer);
            foreach (MatchEvent e in state.Events)
            {
                if (e.Kind == "Shot")
                {
                    rules.Fire(e.Player, new Coord(e.X, e.Y));
                }
                else
                {
                    rules.PassTurn();
                }
            }

            return rules;
        }

        private static bool TryBuildLayout(IList<ShipDto> dtos, out FleetLayout layout)
        {
            layout = null;
            if (dtos == null)
            {
                return false;
            }

            var ships = new List<Ship>(dtos.Count);
            foreach (ShipDto dto in dtos)
            {
                ShipType type = dto == null ? null : ShipType.FindDefault(dto.Type);
                if (type == null)
                {
                    return false;
                }

                ships.Add(new Ship(type, new Coord(dto.X, dto.Y), dto.Vertical ? Orientation.Vertical : Orientation.Horizontal));
            }

            layout = new FleetLayout(ships);
            return true;
        }

        private static ShipDto ToDto(Ship ship) => new ShipDto
        {
            Type = ship.Type.Id,
            X = ship.Origin.X,
            Y = ship.Origin.Y,
            Vertical = ship.Orientation == Orientation.Vertical
        };

        /// <summary>The caller's view. The opponent's fleet is never included; only their sunk ships, via the shot list.</summary>
        private static MatchViewDto BuildView(MatchState state, int me, DateTime now)
        {
            int them = MatchRules.Opponent(me);
            var view = new MatchViewDto
            {
                MatchId = state.Id,
                Version = state.Version,
                Phase = state.Phase,
                You = me,
                YourTurn = state.Phase == PhaseNames.Battle && state.Current == me,
                YouReady = state.Fleets[me] != null,
                OpponentReady = state.Fleets[them] != null,
                MyFleet = state.Fleets[me] == null ? null : state.Fleets[me].Select(Copy).ToList(),
                Winner = state.Winner < 0 ? "None" : state.Winner == me ? "You" : "Opponent",
                EndReason = state.EndReason,
                ServerNowUtc = now.ToString("O"),
                DeadlineUtc = state.DeadlineUtc?.ToString("O"),
                BattleStartedUtc = state.BattleStartedUtc?.ToString("O"),
                FinishedUtc = state.FinishedUtc?.ToString("O"),
                OpponentName = state.Names[them],
                MyTimeouts = state.Timeouts[me],
                OpponentTimeouts = state.Timeouts[them]
            };

            foreach (MatchEvent e in state.Events)
            {
                if (e.Kind != "Shot")
                {
                    continue;
                }

                view.Shots.Add(new ShotDto
                {
                    Seq = e.Seq,
                    ByMe = e.Player == me,
                    X = e.X,
                    Y = e.Y,
                    Result = e.Result,
                    SunkShip = e.SunkShip == null ? null : Copy(e.SunkShip)
                });
            }

            return view;
        }

        private static ShipDto Copy(ShipDto s) => new ShipDto { Type = s.Type, X = s.X, Y = s.Y, Vertical = s.Vertical };
    }
}
