using System;

namespace FleetDuel.Core
{
    /// <summary>Immutable grid cell coordinate. X is the column (0 = 'A'), Y is the row (0 = '1').</summary>
    public readonly struct Coord : IEquatable<Coord>
    {
        public Coord(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }
        public int Y { get; }

        public Coord Offset(int dx, int dy) => new Coord(X + dx, Y + dy);

        public bool IsInside(int gridSize) => X >= 0 && Y >= 0 && X < gridSize && Y < gridSize;

        public bool Equals(Coord other) => X == other.X && Y == other.Y;

        public override bool Equals(object obj) => obj is Coord other && Equals(other);

        public override int GetHashCode() => (X * 397) ^ Y;

        public static bool operator ==(Coord left, Coord right) => left.Equals(right);

        public static bool operator !=(Coord left, Coord right) => !left.Equals(right);

        /// <summary>Human-readable form such as "A1" or "J10".</summary>
        public override string ToString() =>
            X >= 0 && X < 26 && Y >= 0 ? $"{(char)('A' + X)}{Y + 1}" : $"({X},{Y})";

        /// <summary>Parses "C7" style text (case-insensitive). Does not check grid bounds.</summary>
        public static bool TryParse(string text, out Coord coord)
        {
            coord = default;
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            text = text.Trim();
            char column = char.ToUpperInvariant(text[0]);
            if (column < 'A' || column > 'Z' || text.Length < 2)
            {
                return false;
            }

            if (!int.TryParse(text.Substring(1), out int row) || row < 1)
            {
                return false;
            }

            coord = new Coord(column - 'A', row - 1);
            return true;
        }
    }
}
