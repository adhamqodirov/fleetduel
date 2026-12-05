using System;
using System.Collections.Generic;

namespace FleetDuel.Core.Bot
{
    /// <summary>Easy bot: a random cell that has not been shot or cleared yet.</summary>
    public sealed class RandomBotStrategy : IBotStrategy
    {
        private readonly Random _random;

        public RandomBotStrategy(Random random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public Coord ChooseTarget(ShotKnowledge knowledge)
        {
            if (knowledge == null)
            {
                throw new ArgumentNullException(nameof(knowledge));
            }

            List<Coord> unknown = knowledge.GetCells(CellKnowledge.Unknown);
            if (unknown.Count == 0)
            {
                throw new InvalidOperationException("No cells left to target.");
            }

            return unknown[_random.Next(unknown.Count)];
        }
    }
}
