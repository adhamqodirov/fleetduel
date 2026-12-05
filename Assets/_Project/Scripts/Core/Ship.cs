using System;
using System.Collections.Generic;

namespace FleetDuel.Core
{
    /// <summary>A ship of a given type placed at an origin (top-left cell) with an orientation. Immutable.</summary>
    public sealed class Ship
    {
        private readonly Coord[] _cells;

        public Ship(ShipType type, Coord origin, Orientation orientation)
        {
            Type = type ?? throw new ArgumentNullException(nameof(type));
            Origin = origin;
            Orientation = orientation;

            _cells = new Coord[type.Length];
            for (int i = 0; i < type.Length; i++)
            {
                _cells[i] = orientation == Orientation.Horizontal ? origin.Offset(i, 0) : origin.Offset(0, i);
            }
        }

        public ShipType Type { get; }
        public Coord Origin { get; }
        public Orientation Orientation { get; }
        public int Length => Type.Length;

        /// <summary>Cells occupied by the ship, starting at <see cref="Origin"/>.</summary>
        public IReadOnlyList<Coord> Cells => _cells;

        public bool Occupies(Coord cell)
        {
            foreach (Coord own in _cells)
            {
                if (own == cell)
                {
                    return true;
                }
            }

            return false;
        }

        public Ship WithOrigin(Coord origin) => new Ship(Type, origin, Orientation);

        public Ship Rotated() =>
            new Ship(Type, Origin, Orientation == Orientation.Horizontal ? Orientation.Vertical : Orientation.Horizontal);

        /// <summary>
        /// In-bounds cells that touch the ship (including diagonals) but are not part of it.
        /// With the no-touch rule these are guaranteed to be empty water.
        /// </summary>
        public IReadOnlyList<Coord> GetSurroundingCells(int gridSize)
        {
            var result = new List<Coord>();
            var seen = new HashSet<Coord>(_cells);
            foreach (Coord cell in _cells)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        Coord neighbour = cell.Offset(dx, dy);
                        if (neighbour.IsInside(gridSize) && seen.Add(neighbour))
                        {
                            result.Add(neighbour);
                        }
                    }
                }
            }

            return result;
        }

        public override string ToString() => $"{Type.Name} at {Origin} {Orientation}";
    }
}
