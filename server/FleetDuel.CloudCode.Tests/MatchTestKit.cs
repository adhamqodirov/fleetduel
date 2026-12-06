using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FleetDuel.CloudCode.Matches;
using Newtonsoft.Json;

namespace FleetDuel.CloudCode.Tests
{
    /// <summary>Stores matches as JSON (like the real store) with optimistic concurrency, plus failure injection.</summary>
    internal sealed class InMemoryMatchStore : IMatchStore
    {
        private readonly Dictionary<string, (string Json, int Version)> _items = new Dictionary<string, (string, int)>();

        /// <summary>The next N updates report a conflict (as if another request wrote first).</summary>
        public int ConflictNextSaves { get; set; }

        public int SaveCount { get; private set; }

        public Task<LoadedMatch> LoadAsync(string matchId)
        {
            if (!_items.TryGetValue(matchId, out var item))
            {
                return Task.FromResult<LoadedMatch>(null);
            }

            return Task.FromResult(new LoadedMatch(JsonConvert.DeserializeObject<MatchState>(item.Json), "v" + item.Version));
        }

        public Task<bool> SaveAsync(MatchState state, string concurrencyToken)
        {
            if (concurrencyToken == null)
            {
                if (_items.ContainsKey(state.Id))
                {
                    return Task.FromResult(false);
                }

                _items[state.Id] = (JsonConvert.SerializeObject(state), 1);
                SaveCount++;
                return Task.FromResult(true);
            }

            if (ConflictNextSaves > 0)
            {
                ConflictNextSaves--;
                return Task.FromResult(false);
            }

            if (!_items.TryGetValue(state.Id, out var existing) || "v" + existing.Version != concurrencyToken)
            {
                return Task.FromResult(false);
            }

            _items[state.Id] = (JsonConvert.SerializeObject(state), existing.Version + 1);
            SaveCount++;
            return Task.FromResult(true);
        }
    }

    internal sealed class FakeClock : IClock
    {
        public DateTime UtcNow { get; set; } = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        public void Advance(double seconds) => UtcNow = UtcNow.AddSeconds(seconds);
    }

    internal sealed class FakeLobbies : ILobbyDirectory
    {
        private readonly Dictionary<string, List<string>> _lobbies = new Dictionary<string, List<string>>();

        public void Add(string lobbyId, params string[] players) => _lobbies[lobbyId] = new List<string>(players);

        public Task<IReadOnlyList<string>> GetPlayerIdsAsync(string lobbyId) =>
            Task.FromResult<IReadOnlyList<string>>(_lobbies.TryGetValue(lobbyId, out var list) ? list : null);
    }

    internal sealed class FixedRandom : IRandomSource
    {
        public FixedRandom(int value)
        {
            Value = value;
        }

        public int Value { get; }

        public int NextCoinFlip() => Value;
    }

    internal static class Fleets
    {
        // Rows 0,2,4,6,8: a gap row between ships, so nothing touches.
        public static List<ShipDto> Left() => new List<ShipDto>
        {
            new ShipDto { Type = "carrier", X = 0, Y = 0 },
            new ShipDto { Type = "battleship", X = 0, Y = 2 },
            new ShipDto { Type = "cruiser", X = 0, Y = 4 },
            new ShipDto { Type = "submarine", X = 0, Y = 6 },
            new ShipDto { Type = "destroyer", X = 0, Y = 8 }
        };

        // The same shape mirrored to the right edge, so the two fleets occupy different cells.
        public static List<ShipDto> Right() => new List<ShipDto>
        {
            new ShipDto { Type = "carrier", X = 5, Y = 1 },
            new ShipDto { Type = "battleship", X = 6, Y = 3 },
            new ShipDto { Type = "cruiser", X = 7, Y = 5 },
            new ShipDto { Type = "submarine", X = 7, Y = 7 },
            new ShipDto { Type = "destroyer", X = 8, Y = 9 }
        };

        /// <summary>All cells of a fleet, row by row, for scripted "sink everything" shooting.</summary>
        public static IEnumerable<(int X, int Y)> Cells(List<ShipDto> fleet)
        {
            foreach (ShipDto ship in fleet)
            {
                int length = ship.Type switch
                {
                    "carrier" => 5,
                    "battleship" => 4,
                    "cruiser" => 3,
                    "submarine" => 3,
                    _ => 2
                };
                for (int i = 0; i < length; i++)
                {
                    yield return ship.Vertical ? (ship.X, ship.Y + i) : (ship.X + i, ship.Y);
                }
            }
        }
    }

    /// <summary>A match in progress with two named players, ready for assertions.</summary>
    internal sealed class MatchHarness
    {
        public const string Lobby = "lobby-1";
        public const string Alice = "alice";
        public const string Bob = "bob";

        public MatchHarness(int firstPlayer = 0)
        {
            Store = new InMemoryMatchStore();
            Clock = new FakeClock();
            Lobbies = new FakeLobbies();
            Lobbies.Add(Lobby, Alice, Bob);
            Service = new MatchService(Store, Lobbies, Clock, new FixedRandom(firstPlayer));
        }

        public InMemoryMatchStore Store { get; }
        public FakeClock Clock { get; }
        public FakeLobbies Lobbies { get; }
        public MatchService Service { get; }

        public string Player(int index) => index == 0 ? Alice : Bob;

        /// <summary>Creates the match and submits both fleets (Alice = Left, Bob = Right). Alice is player 0.</summary>
        public async Task StartBattleAsync()
        {
            await Service.CreateMatchAsync(Alice, Lobby);
            await Service.SubmitFleetAsync(Alice, Lobby, Fleets.Left());
            await Service.SubmitFleetAsync(Bob, Lobby, Fleets.Right());
        }

        public Task<MatchResponse> Fire(string player, int x, int y, string id = null) =>
            Service.FireAsync(player, Lobby, x, y, id ?? Guid.NewGuid().ToString("N"));

        public Task<MatchResponse> View(string player) => Service.GetMatchViewAsync(player, Lobby);
    }
}
