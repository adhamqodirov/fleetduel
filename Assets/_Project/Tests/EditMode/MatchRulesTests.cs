using FleetDuel.Core;
using NUnit.Framework;
using static FleetDuel.Tests.EditMode.TestFleets;

namespace FleetDuel.Tests.EditMode
{
    public class MatchRulesTests
    {
        // Each player has one destroyer at A1-B1 (player 0) / E5-F5 (player 1).
        private static MatchRules NewMatch(bool extraShotOnHit = true, int firstPlayer = 0)
        {
            RulesSettings rules = SingleDestroyerRules(extraShotOnHit);
            return new MatchRules(rules, SingleDestroyerBoard(rules, 0, 0), SingleDestroyerBoard(rules, 4, 4), firstPlayer);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void FirstPlayer_HasTheFirstTurn(int first)
        {
            Assert.AreEqual(first, NewMatch(firstPlayer: first).CurrentPlayer);
        }

        [Test]
        public void Miss_PassesTheTurn()
        {
            MatchRules match = NewMatch();
            ShotOutcome outcome = match.Fire(0, C(9, 9));
            Assert.AreEqual(ShotResultKind.Miss, outcome.Result.Kind);
            Assert.AreEqual(1, outcome.NextPlayer);
            Assert.AreEqual(1, match.CurrentPlayer);
        }

        [Test]
        public void Hit_KeepsTheTurn_WithExtraShotRule()
        {
            MatchRules match = NewMatch();
            ShotOutcome outcome = match.Fire(0, C(4, 4));
            Assert.AreEqual(ShotResultKind.Hit, outcome.Result.Kind);
            Assert.AreEqual(0, outcome.NextPlayer);
        }

        [Test]
        public void Hit_PassesTheTurn_WithoutExtraShotRule()
        {
            MatchRules match = NewMatch(extraShotOnHit: false);
            ShotOutcome outcome = match.Fire(0, C(4, 4));
            Assert.AreEqual(ShotResultKind.Hit, outcome.Result.Kind);
            Assert.AreEqual(1, outcome.NextPlayer);
        }

        [Test]
        public void Sunk_KeepsTheTurn_WhenShipsRemain()
        {
            RulesSettings rules = new RulesSettings(10, new[] { ShipType.Destroyer, ShipType.Destroyer }, false, true);
            Board board1 = new Board(rules, new FleetLayout(new[] { H(ShipType.Destroyer, 0, 0), H(ShipType.Destroyer, 0, 5) }));
            Board board0 = new Board(rules, new FleetLayout(new[] { H(ShipType.Destroyer, 0, 0), H(ShipType.Destroyer, 0, 5) }));
            var match = new MatchRules(rules, board0, board1, 0);

            match.Fire(0, C(0, 0));
            ShotOutcome outcome = match.Fire(0, C(1, 0));
            Assert.AreEqual(ShotResultKind.Sunk, outcome.Result.Kind);
            Assert.IsFalse(outcome.IsMatchOver);
            Assert.AreEqual(0, outcome.NextPlayer);
        }

        [Test]
        public void AlreadyShot_KeepsTheTurn()
        {
            MatchRules match = NewMatch();
            match.Fire(0, C(4, 4)); // hit, still player 0
            ShotOutcome outcome = match.Fire(0, C(4, 4));
            Assert.AreEqual(ShotResultKind.AlreadyShot, outcome.Result.Kind);
            Assert.IsFalse(outcome.IsRejected);
            Assert.AreEqual(0, match.CurrentPlayer);
        }

        [Test]
        public void InvalidCoordinate_KeepsTheTurn()
        {
            MatchRules match = NewMatch();
            ShotOutcome outcome = match.Fire(0, C(42, 0));
            Assert.AreEqual(ShotResultKind.Invalid, outcome.Result.Kind);
            Assert.AreEqual(0, match.CurrentPlayer);
        }

        [Test]
        public void FiringOutOfTurn_IsRejected_WithoutTouchingTheBoard()
        {
            MatchRules match = NewMatch();
            ShotOutcome outcome = match.Fire(1, C(0, 0));
            Assert.AreEqual(FireError.NotYourTurn, outcome.Error);
            Assert.IsNull(outcome.Result);
            Assert.AreEqual(0, match.GetBoard(0).ShotCount);
        }

        [Test]
        public void UnknownPlayer_IsRejected()
        {
            Assert.AreEqual(FireError.InvalidPlayer, NewMatch().Fire(2, C(0, 0)).Error);
        }

        [Test]
        public void SinkingTheLastShip_WinsTheMatch()
        {
            MatchRules match = NewMatch();
            match.Fire(0, C(4, 4));
            ShotOutcome outcome = match.Fire(0, C(5, 4));

            Assert.AreEqual(ShotResultKind.Sunk, outcome.Result.Kind);
            Assert.IsTrue(outcome.IsMatchOver);
            Assert.AreEqual(0, outcome.Winner);
            Assert.IsTrue(match.IsFinished);
            Assert.AreEqual(0, match.Winner);
        }

        [Test]
        public void SecondPlayer_CanWin()
        {
            MatchRules match = NewMatch(firstPlayer: 1);
            match.Fire(1, C(0, 0));
            match.Fire(1, C(1, 0));
            Assert.AreEqual(1, match.Winner);
        }

        [Test]
        public void SinkingTheLastShip_WinsEvenWithoutExtraShotRule()
        {
            MatchRules match = NewMatch(extraShotOnHit: false);
            match.Fire(0, C(4, 4)); // hit → turn passes
            match.Fire(1, C(9, 9)); // miss → back to 0
            ShotOutcome outcome = match.Fire(0, C(5, 4));
            Assert.IsTrue(outcome.IsMatchOver);
            Assert.AreEqual(0, outcome.Winner);
        }

        [Test]
        public void FiringAfterTheMatchEnds_IsRejected()
        {
            MatchRules match = NewMatch();
            match.Fire(0, C(4, 4));
            match.Fire(0, C(5, 4));
            Assert.AreEqual(FireError.MatchFinished, match.Fire(0, C(0, 9)).Error);
            Assert.AreEqual(FireError.MatchFinished, match.Fire(1, C(0, 9)).Error);
        }

        [Test]
        public void Forfeit_GivesTheWinToTheOpponent()
        {
            MatchRules match = NewMatch();
            match.Forfeit(0);
            Assert.IsTrue(match.IsFinished);
            Assert.AreEqual(1, match.Winner);

            match.Forfeit(1); // no effect once finished
            Assert.AreEqual(1, match.Winner);
        }

        [Test]
        public void PassTurn_SwitchesThePlayer()
        {
            MatchRules match = NewMatch();
            match.PassTurn();
            Assert.AreEqual(1, match.CurrentPlayer);
        }
    }
}
