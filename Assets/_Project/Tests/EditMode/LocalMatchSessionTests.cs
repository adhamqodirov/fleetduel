using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FleetDuel.Application;
using FleetDuel.Core;
using FleetDuel.Core.Bot;
using NUnit.Framework;

namespace FleetDuel.Tests.EditMode
{
    public class LocalMatchSessionTests
    {
        private static readonly System.Func<int, CancellationToken, Task> Instant = (ms, token) => Task.CompletedTask;

        private static LocalMatchSession NewSession(int seed) =>
            new LocalMatchSession(RulesSettings.Default, BotDifficulty.Normal, seed, Instant);

        [Test]
        public void StartsInPlacement()
        {
            using (LocalMatchSession session = NewSession(1))
            {
                Assert.AreEqual(MatchPhase.Placement, session.View.Phase);
                Assert.AreEqual(GameFlowState.Placement, GameFlow.Derive(session.View));
            }
        }

        [Test]
        public void InvalidFleet_IsRejected()
        {
            using (LocalMatchSession session = NewSession(1))
            {
                var ships = TestFleets.DefaultShips();
                ships.RemoveAt(0);
                Assert.IsFalse(session.SubmitFleetAsync(new FleetLayout(ships)).Result);
                Assert.AreEqual(MatchPhase.Placement, session.View.Phase);
            }
        }

        [Test]
        public void ValidFleet_StartsTheBattle_AndItIsMyTurnAfterTheBotIsDone()
        {
            using (LocalMatchSession session = NewSession(3))
            {
                Assert.IsTrue(session.SubmitFleetAsync(TestFleets.DefaultLayout()).Result);
                Assert.IsTrue(session.BotTurnTask.IsCompleted);
                Assert.AreEqual(MatchPhase.Battle, session.View.Phase);
                Assert.IsTrue(session.View.IsMyTurn);
            }
        }

        [Test]
        public void AlreadyShotCell_IsNotAccepted()
        {
            using (LocalMatchSession session = NewSession(5))
            {
                session.SubmitFleetAsync(TestFleets.DefaultLayout()).Wait();
                Coord target = FirstUnknown(session.View.EnemyGrid);
                Assert.IsTrue(session.FireAsync(target).Result);

                if (session.View.Phase == MatchPhase.Battle && session.View.IsMyTurn)
                {
                    Assert.IsFalse(session.FireAsync(target).Result);
                }
            }
        }

        [Test]
        public void FullGame_EndsWithAWinner_AndConsistentEvents([Values(1, 2, 3, 4, 5, 6, 7, 8)] int seed)
        {
            using (LocalMatchSession session = NewSession(seed))
            {
                var events = new List<ShotEvent>();
                var flowStates = new List<GameFlowState>();
                session.ShotResolved += events.Add;
                var flow = new GameFlow(session);
                flow.Changed += (from, to) => flowStates.Add(to);

                session.SubmitFleetAsync(TestFleets.DefaultLayout()).Wait();

                // Fire at every cell in order; the bot answers instantly between my turns.
                for (int guard = 0; guard < 200 && session.View.Phase != MatchPhase.Finished; guard++)
                {
                    Assert.IsTrue(session.View.IsMyTurn, "after the bot's instant turns it must be my turn");
                    Assert.IsTrue(session.FireAsync(FirstUnknown(session.View.EnemyGrid)).Result);
                }

                MatchView view = session.View;
                Assert.AreEqual(MatchPhase.Finished, view.Phase);
                Assert.AreNotEqual(MatchResult.None, view.Result);
                Assert.AreEqual(MatchEndReason.FleetDestroyed, view.EndReason);
                Assert.AreEqual(GameFlowState.Finished, flow.State);
                Assert.AreEqual(GameFlowState.Finished, flowStates[flowStates.Count - 1]);

                int myShots = events.FindAll(e => e.ByMe).Count;
                Assert.AreEqual(view.ShotsFired, myShots);
                Assert.AreEqual(view.MyGrid.ShotsFired, events.Count - myShots);

                if (view.Result == MatchResult.Won)
                {
                    Assert.AreEqual(RulesSettings.Default.Fleet.Count, view.EnemyGrid.SunkShips.Count);
                }
                else
                {
                    Assert.AreEqual(RulesSettings.Default.Fleet.Count, view.MyGrid.SunkShips.Count);
                }

                Assert.IsFalse(session.FireAsync(new Coord(0, 0)).Result, "no shots after the end");
                flow.Dispose();
            }
        }

        [Test]
        public void Forfeit_LosesTheMatch()
        {
            using (LocalMatchSession session = NewSession(9))
            {
                session.SubmitFleetAsync(TestFleets.DefaultLayout()).Wait();
                session.ForfeitAsync().Wait();
                Assert.AreEqual(MatchPhase.Finished, session.View.Phase);
                Assert.AreEqual(MatchResult.Lost, session.View.Result);
                Assert.AreEqual(MatchEndReason.Forfeit, session.View.EndReason);
            }
        }

        [Test]
        public void Statistics_RecordFinishedMatches()
        {
            var stats = new ModeStatistics();
            using (LocalMatchSession session = NewSession(11))
            {
                session.SubmitFleetAsync(TestFleets.DefaultLayout()).Wait();
                session.FireAsync(FirstUnknown(session.View.EnemyGrid)).Wait();
                session.ForfeitAsync().Wait();
                stats.Record(session.View);
            }

            Assert.AreEqual(1, stats.Losses);
            Assert.AreEqual(1, stats.Games);
            Assert.GreaterOrEqual(stats.ShotsFired, 1);
        }

        private static Coord FirstUnknown(ShotKnowledge grid)
        {
            for (int y = 0; y < grid.GridSize; y++)
            {
                for (int x = 0; x < grid.GridSize; x++)
                {
                    var cell = new Coord(x, y);
                    if (grid.CanTarget(cell))
                    {
                        return cell;
                    }
                }
            }

            Assert.Fail("no targetable cell left");
            return default;
        }
    }
}
