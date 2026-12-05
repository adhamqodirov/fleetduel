using System;
using System.Collections.Generic;
using FleetDuel.Core;
using FleetDuel.Core.Bot;
using NUnit.Framework;
using static FleetDuel.Tests.EditMode.TestFleets;

namespace FleetDuel.Tests.EditMode
{
    public class BotStrategyTests
    {
        /// <summary>Plays one bot against a random fleet until every ship sinks; returns the number of shots.</summary>
        private static int PlayToTheEnd(BotDifficulty difficulty, int seed)
        {
            RulesSettings rules = RulesSettings.Default;
            var board = new Board(rules, RandomFleetGenerator.Generate(rules, seed));
            var knowledge = new ShotKnowledge(rules);
            IBotStrategy bot = BotStrategyFactory.Create(difficulty, new Random(seed * 31 + 7));
            int cellCount = rules.GridSize * rules.GridSize;

            for (int shots = 1; shots <= cellCount; shots++)
            {
                Coord target = bot.ChooseTarget(knowledge);
                Assert.IsTrue(knowledge.CanTarget(target), $"seed {seed}: bot chose {target}, which is not targetable");

                ShotResult result = ShotResolver.Fire(board, target);
                Assert.IsTrue(result.IsNewShot, $"seed {seed}: bot shot {target} → {result.Kind}");
                knowledge.Apply(result);

                if (board.AllShipsSunk)
                {
                    return shots;
                }
            }

            Assert.Fail($"seed {seed}: {difficulty} bot did not finish within {cellCount} shots");
            return -1;
        }

        [Test]
        public void EasyBot_AlwaysFinishesAGame_WithinOneHundredShots()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                Assert.LessOrEqual(PlayToTheEnd(BotDifficulty.Easy, seed), 100);
            }
        }

        [Test]
        public void NormalBot_AlwaysFinishesAGame_WithinOneHundredShots()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                Assert.LessOrEqual(PlayToTheEnd(BotDifficulty.Normal, seed), 100);
            }
        }

        [Test]
        public void NormalBot_IsClearlyBetterThanEasyBot_OnAverage()
        {
            int easy = 0, normal = 0;
            for (int seed = 0; seed < 50; seed++)
            {
                easy += PlayToTheEnd(BotDifficulty.Easy, seed);
                normal += PlayToTheEnd(BotDifficulty.Normal, seed);
            }

            Assert.Less(normal / 50.0, easy / 50.0 * 0.8, $"normal avg {normal / 50.0}, easy avg {easy / 50.0}");
        }

        [Test]
        public void NormalBot_TargetsANeighbour_AfterAHit()
        {
            RulesSettings rules = RulesSettings.Default;
            var knowledge = new ShotKnowledge(rules);
            knowledge.Apply(ShotResult.Hit(C(5, 5)));
            var bot = new HuntTargetBotStrategy(new Random(1));

            var neighbours = new HashSet<Coord> { C(4, 5), C(6, 5), C(5, 4), C(5, 6) };
            for (int i = 0; i < 20; i++)
            {
                Assert.IsTrue(neighbours.Contains(bot.ChooseTarget(knowledge)));
            }
        }

        [Test]
        public void NormalBot_ExtendsALineOfHits()
        {
            RulesSettings rules = RulesSettings.Default;
            var knowledge = new ShotKnowledge(rules);
            knowledge.Apply(ShotResult.Hit(C(5, 5)));
            knowledge.Apply(ShotResult.Hit(C(6, 5)));
            var bot = new HuntTargetBotStrategy(new Random(1));

            var ends = new HashSet<Coord> { C(4, 5), C(7, 5) };
            for (int i = 0; i < 20; i++)
            {
                Assert.IsTrue(ends.Contains(bot.ChooseTarget(knowledge)));
            }
        }

        [Test]
        public void ShotKnowledge_ClearsCellsAroundASunkShip()
        {
            RulesSettings rules = RulesSettings.Default;
            Board board = DefaultBoard(rules);
            var knowledge = new ShotKnowledge(rules);
            knowledge.Apply(ShotResolver.Fire(board, C(0, 8)));
            knowledge.Apply(ShotResolver.Fire(board, C(1, 8)));

            Assert.AreEqual(CellKnowledge.Sunk, knowledge[C(0, 8)]);
            Assert.AreEqual(CellKnowledge.Cleared, knowledge[C(2, 8)]);
            Assert.IsFalse(knowledge.CanTarget(C(1, 9)));
            Assert.AreEqual(1, knowledge.SunkShips.Count);
            Assert.AreEqual(4, knowledge.RemainingShipTypes().Count);
        }
    }
}
