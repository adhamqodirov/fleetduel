using System;
using System.Collections.Generic;

namespace FleetDuel.Core.Bot
{
    /// <summary>
    /// Normal bot. Hunt: random cells on a parity lattice sized by the smallest remaining ship.
    /// Target: after a hit, extend along the line of hits, otherwise try orthogonal neighbours, until the ship sinks.
    /// </summary>
    public sealed class HuntTargetBotStrategy : IBotStrategy
    {
        private static readonly Coord[] Directions =
        {
            new Coord(1, 0), new Coord(-1, 0), new Coord(0, 1), new Coord(0, -1)
        };

        private readonly Random _random;
        private readonly int _parityOffset;

        public HuntTargetBotStrategy(Random random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _parityOffset = _random.Next(2);
        }

        public Coord ChooseTarget(ShotKnowledge knowledge)
        {
            if (knowledge == null)
            {
                throw new ArgumentNullException(nameof(knowledge));
            }

            List<Coord> hits = knowledge.GetCells(CellKnowledge.Hit);
            if (hits.Count > 0)
            {
                List<Coord> targets = FindTargetCandidates(knowledge, hits);
                if (targets.Count > 0)
                {
                    return targets[_random.Next(targets.Count)];
                }
            }

            return Hunt(knowledge);
        }

        private static List<Coord> FindTargetCandidates(ShotKnowledge knowledge, List<Coord> hits)
        {
            var hitSet = new HashSet<Coord>(hits);
            var lineEnds = new List<Coord>();
            var neighbours = new List<Coord>();

            foreach (Coord hit in hits)
            {
                foreach (Coord dir in Directions)
                {
                    Coord next = hit.Offset(dir.X, dir.Y);
                    if (!knowledge.CanTarget(next))
                    {
                        continue;
                    }

                    neighbours.Add(next);

                    // A hit behind us in the opposite direction means we are extending a line of hits.
                    if (hitSet.Contains(hit.Offset(-dir.X, -dir.Y)))
                    {
                        lineEnds.Add(next);
                    }
                }
            }

            return lineEnds.Count > 0 ? lineEnds : neighbours;
        }

        private Coord Hunt(ShotKnowledge knowledge)
        {
            int smallest = int.MaxValue;
            foreach (ShipType type in knowledge.RemainingShipTypes())
            {
                smallest = Math.Min(smallest, type.Length);
            }

            int modulus = smallest == int.MaxValue ? 1 : Math.Max(1, smallest);
            List<Coord> unknown = knowledge.GetCells(CellKnowledge.Unknown);
            if (unknown.Count == 0)
            {
                throw new InvalidOperationException("No cells left to target.");
            }

            var lattice = new List<Coord>();
            foreach (Coord cell in unknown)
            {
                if ((cell.X + cell.Y + _parityOffset) % modulus == 0)
                {
                    lattice.Add(cell);
                }
            }

            List<Coord> pool = lattice.Count > 0 ? lattice : unknown;
            return pool[_random.Next(pool.Count)];
        }
    }
}
