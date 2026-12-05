using System;
using System.Collections.Generic;

namespace FleetDuel.Core
{
    /// <summary>Builds random valid layouts (auto-place, bot fleets, server auto-place on timeout).</summary>
    public static class RandomFleetGenerator
    {
        public const int MaxAttempts = 200;

        public static FleetLayout Generate(RulesSettings rules, int seed) => Generate(rules, new Random(seed));

        /// <exception cref="InvalidOperationException">No valid layout found (the rules are likely impossible).</exception>
        public static FleetLayout Generate(RulesSettings rules, Random random)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            // Longest ships first: they have the fewest options.
            List<ShipType> order = StableSortByLengthDescending(rules.Fleet);

            var placed = new List<Ship>(order.Count);
            var candidates = new List<Ship>();

            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                placed.Clear();
                bool failed = false;

                foreach (ShipType type in order)
                {
                    candidates.Clear();
                    for (int y = 0; y < rules.GridSize; y++)
                    {
                        for (int x = 0; x < rules.GridSize; x++)
                        {
                            AddIfPlaceable(rules, placed, candidates, new Ship(type, new Coord(x, y), Orientation.Horizontal));
                            if (type.Length > 1)
                            {
                                AddIfPlaceable(rules, placed, candidates, new Ship(type, new Coord(x, y), Orientation.Vertical));
                            }
                        }
                    }

                    if (candidates.Count == 0)
                    {
                        failed = true;
                        break;
                    }

                    placed.Add(candidates[random.Next(candidates.Count)]);
                }

                if (!failed)
                {
                    return new FleetLayout(placed);
                }
            }

            throw new InvalidOperationException($"Could not place the fleet after {MaxAttempts} attempts.");
        }

        private static void AddIfPlaceable(RulesSettings rules, List<Ship> placed, List<Ship> candidates, Ship ship)
        {
            if (PlacementValidator.CanPlace(rules, placed, ship))
            {
                candidates.Add(ship);
            }
        }

        // List<T>.Sort is not stable; an explicit stable sort keeps generation deterministic across runtimes.
        private static List<ShipType> StableSortByLengthDescending(IReadOnlyList<ShipType> fleet)
        {
            var result = new List<ShipType>(fleet.Count);
            foreach (ShipType type in fleet)
            {
                int index = result.Count;
                while (index > 0 && result[index - 1].Length < type.Length)
                {
                    index--;
                }

                result.Insert(index, type);
            }

            return result;
        }
    }
}
