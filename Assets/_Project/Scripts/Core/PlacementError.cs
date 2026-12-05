namespace FleetDuel.Core
{
    /// <summary>One problem found by <see cref="PlacementValidator"/>.</summary>
    public sealed class PlacementError
    {
        public const int NoShip = -1;

        public PlacementError(PlacementErrorKind kind, int shipIndex, int otherShipIndex, Coord? cell, ShipType shipType)
        {
            Kind = kind;
            ShipIndex = shipIndex;
            OtherShipIndex = otherShipIndex;
            Cell = cell;
            ShipType = shipType;
        }

        public PlacementErrorKind Kind { get; }

        /// <summary>Index in the layout of the offending ship, or <see cref="NoShip"/> (e.g. for a missing ship).</summary>
        public int ShipIndex { get; }

        /// <summary>Second ship involved in an overlap or touch, otherwise <see cref="NoShip"/>.</summary>
        public int OtherShipIndex { get; }

        /// <summary>A cell that shows the problem, when there is one.</summary>
        public Coord? Cell { get; }

        /// <summary>Ship type the error is about (always set).</summary>
        public ShipType ShipType { get; }

        public override string ToString()
        {
            switch (Kind)
            {
                case PlacementErrorKind.OutOfBounds:
                    return $"Ship #{ShipIndex} ({ShipType.Name}) is out of bounds at {Cell}.";
                case PlacementErrorKind.Overlap:
                    return $"Ship #{ShipIndex} ({ShipType.Name}) overlaps ship #{OtherShipIndex} at {Cell}.";
                case PlacementErrorKind.Touching:
                    return $"Ship #{ShipIndex} ({ShipType.Name}) touches ship #{OtherShipIndex}.";
                case PlacementErrorKind.MissingShip:
                    return $"Fleet is missing a {ShipType.Name}.";
                default:
                    return $"Ship #{ShipIndex} ({ShipType.Name}) is not part of the fleet.";
            }
        }
    }
}
