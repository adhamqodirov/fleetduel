using System;
using System.Collections.Generic;

namespace FleetDuel.Core
{
    /// <summary>Kind of ship (name and length). Two types are equal when their ids are equal.</summary>
    public sealed class ShipType : IEquatable<ShipType>
    {
        public static readonly ShipType Carrier = new ShipType("carrier", "Carrier", 5);
        public static readonly ShipType Battleship = new ShipType("battleship", "Battleship", 4);
        public static readonly ShipType Cruiser = new ShipType("cruiser", "Cruiser", 3);
        public static readonly ShipType Submarine = new ShipType("submarine", "Submarine", 3);
        public static readonly ShipType Destroyer = new ShipType("destroyer", "Destroyer", 2);

        /// <summary>Default fleet from GAME_DESIGN.md §3: 5, 4, 3, 3, 2.</summary>
        public static readonly IReadOnlyList<ShipType> DefaultFleet =
            new[] { Carrier, Battleship, Cruiser, Submarine, Destroyer };

        public ShipType(string id, string name, int length)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("Ship type id is required.", nameof(id));
            }

            if (length < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(length), length, "Ship length must be at least 1.");
            }

            Id = id;
            Name = string.IsNullOrEmpty(name) ? id : name;
            Length = length;
        }

        public string Id { get; }
        public string Name { get; }
        public int Length { get; }

        /// <summary>Looks up one of the built-in types by id; returns null when unknown.</summary>
        public static ShipType FindDefault(string id)
        {
            foreach (ShipType type in DefaultFleet)
            {
                if (type.Id == id)
                {
                    return type;
                }
            }

            return null;
        }

        public bool Equals(ShipType other) => other is object && string.Equals(Id, other.Id, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is ShipType other && Equals(other);

        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Id);

        public static bool operator ==(ShipType left, ShipType right) =>
            left is null ? right is null : left.Equals(right);

        public static bool operator !=(ShipType left, ShipType right) => !(left == right);

        public override string ToString() => $"{Name} ({Length})";
    }
}
