using System;
using System.Collections.Generic;

namespace FleetDuel.Core
{
    /// <summary>Checks fleet layouts against <see cref="RulesSettings"/>. Used for UX on the client and for trust on the server.</summary>
    public static class PlacementValidator
    {
        /// <summary>Returns every problem with the layout; an empty list means the layout is valid.</summary>
        public static IReadOnlyList<PlacementError> Validate(RulesSettings rules, FleetLayout layout)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            var errors = new List<PlacementError>();
            IReadOnlyList<Ship> ships = layout.Ships;

            for (int i = 0; i < ships.Count; i++)
            {
                foreach (Coord cell in ships[i].Cells)
                {
                    if (!cell.IsInside(rules.GridSize))
                    {
                        errors.Add(new PlacementError(PlacementErrorKind.OutOfBounds, i, PlacementError.NoShip, cell, ships[i].Type));
                        break;
                    }
                }
            }

            for (int i = 0; i < ships.Count; i++)
            {
                for (int j = i + 1; j < ships.Count; j++)
                {
                    Coord? shared = FindOverlap(ships[i], ships[j]);
                    if (shared.HasValue)
                    {
                        errors.Add(new PlacementError(PlacementErrorKind.Overlap, i, j, shared, ships[i].Type));
                    }
                    else if (!rules.ShipsMayTouch && Touches(ships[i], ships[j]))
                    {
                        errors.Add(new PlacementError(PlacementErrorKind.Touching, i, j, null, ships[i].Type));
                    }
                }
            }

            var remaining = new Dictionary<string, int>(StringComparer.Ordinal);
            var typesById = new Dictionary<string, ShipType>(StringComparer.Ordinal);
            foreach (ShipType type in rules.Fleet)
            {
                remaining.TryGetValue(type.Id, out int count);
                remaining[type.Id] = count + 1;
                typesById[type.Id] = type;
            }

            for (int i = 0; i < ships.Count; i++)
            {
                ShipType type = ships[i].Type;
                bool known = typesById.TryGetValue(type.Id, out ShipType expected) && expected.Length == type.Length;
                if (known && remaining[type.Id] > 0)
                {
                    remaining[type.Id]--;
                }
                else
                {
                    errors.Add(new PlacementError(PlacementErrorKind.UnexpectedShip, i, PlacementError.NoShip, ships[i].Origin, type));
                }
            }

            foreach (KeyValuePair<string, int> pair in remaining)
            {
                for (int n = 0; n < pair.Value; n++)
                {
                    errors.Add(new PlacementError(PlacementErrorKind.MissingShip, PlacementError.NoShip, PlacementError.NoShip, null, typesById[pair.Key]));
                }
            }

            return errors;
        }

        public static bool IsValid(RulesSettings rules, FleetLayout layout) => Validate(rules, layout).Count == 0;

        /// <summary>
        /// Whether <paramref name="candidate"/> can be added next to <paramref name="placedShips"/>: inside the grid,
        /// no overlap and, unless allowed, no touching. Does not check fleet composition.
        /// </summary>
        public static bool CanPlace(RulesSettings rules, IEnumerable<Ship> placedShips, Ship candidate)
        {
            if (rules == null)
            {
                throw new ArgumentNullException(nameof(rules));
            }

            if (candidate == null)
            {
                throw new ArgumentNullException(nameof(candidate));
            }

            foreach (Coord cell in candidate.Cells)
            {
                if (!cell.IsInside(rules.GridSize))
                {
                    return false;
                }
            }

            if (placedShips == null)
            {
                return true;
            }

            foreach (Ship other in placedShips)
            {
                if (ReferenceEquals(other, candidate))
                {
                    continue;
                }

                if (FindOverlap(candidate, other).HasValue)
                {
                    return false;
                }

                if (!rules.ShipsMayTouch && Touches(candidate, other))
                {
                    return false;
                }
            }

            return true;
        }

        private static Coord? FindOverlap(Ship a, Ship b)
        {
            foreach (Coord cell in a.Cells)
            {
                if (b.Occupies(cell))
                {
                    return cell;
                }
            }

            return null;
        }

        /// <summary>True when any cells of the two ships are adjacent, including diagonally.</summary>
        private static bool Touches(Ship a, Ship b)
        {
            foreach (Coord ca in a.Cells)
            {
                foreach (Coord cb in b.Cells)
                {
                    if (Math.Abs(ca.X - cb.X) <= 1 && Math.Abs(ca.Y - cb.Y) <= 1)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
