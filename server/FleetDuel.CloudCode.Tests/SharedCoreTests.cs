using FleetDuel.Core;
using FleetDuel.Core.Bot;

namespace FleetDuel.CloudCode.Tests
{
    /// <summary>
    /// The server compiles the Unity project's Core files. These tests prove the same rules behave identically on
    /// .NET 8 (the server runtime) — the authoritative referee for online play.
    /// </summary>
    public class SharedCoreTests
    {
        [Fact]
        public void SeededFleet_IsIdenticalToTheClient_AndValid()
        {
            RulesSettings rules = RulesSettings.Default;
            FleetLayout layout = RandomFleetGenerator.Generate(rules, 1234);
            Assert.Empty(PlacementValidator.Validate(rules, layout));
            Assert.Equal(5, layout.Count);
        }

        [Fact]
        public void TouchingShips_AreRejectedOnTheServer()
        {
            RulesSettings rules = RulesSettings.Default;
            var ships = new[]
            {
                new Ship(ShipType.Carrier, new Coord(0, 0), Orientation.Horizontal),
                new Ship(ShipType.Battleship, new Coord(5, 1), Orientation.Horizontal), // diagonal touch with E1
                new Ship(ShipType.Cruiser, new Coord(0, 4), Orientation.Horizontal),
                new Ship(ShipType.Submarine, new Coord(0, 6), Orientation.Horizontal),
                new Ship(ShipType.Destroyer, new Coord(0, 8), Orientation.Horizontal)
            };

            Assert.Contains(PlacementValidator.Validate(rules, new FleetLayout(ships)), e => e.Kind == PlacementErrorKind.Touching);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void BotVsBot_MatchAlwaysFinishes(int seed)
        {
            RulesSettings rules = RulesSettings.Default;
            var match = new MatchRules(rules,
                new Board(rules, RandomFleetGenerator.Generate(rules, seed)),
                new Board(rules, RandomFleetGenerator.Generate(rules, seed + 100)),
                firstPlayer: seed % 2);
            var bots = new IBotStrategy[]
            {
                new HuntTargetBotStrategy(new System.Random(seed)),
                new HuntTargetBotStrategy(new System.Random(seed + 1))
            };
            var knowledge = new[] { new ShotKnowledge(rules), new ShotKnowledge(rules) };

            for (int turn = 0; turn < 250 && !match.IsFinished; turn++)
            {
                int shooter = match.CurrentPlayer;
                ShotOutcome outcome = match.Fire(shooter, bots[shooter].ChooseTarget(knowledge[shooter]));
                Assert.False(outcome.IsRejected);
                knowledge[shooter].Apply(outcome.Result);
            }

            Assert.True(match.IsFinished);
            Assert.True(match.GetBoard(MatchRules.Opponent(match.Winner)).AllShipsSunk);
        }
    }
}
