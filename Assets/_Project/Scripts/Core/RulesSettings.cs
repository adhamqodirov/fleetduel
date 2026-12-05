using System;
using System.Collections.Generic;

namespace FleetDuel.Core
{
    /// <summary>
    /// Rule variant for a match (GAME_DESIGN.md §3). Plain data: filled from the RulesConfig asset on the client
    /// and from constants on the server.
    /// </summary>
    public sealed class RulesSettings
    {
        public const int MaxGridSize = 26;

        private readonly ShipType[] _fleet;

        public RulesSettings(int gridSize, IEnumerable<ShipType> fleet, bool shipsMayTouch, bool extraShotOnHit)
        {
            if (gridSize < 1 || gridSize > MaxGridSize)
            {
                throw new ArgumentOutOfRangeException(nameof(gridSize), gridSize, $"Grid size must be 1..{MaxGridSize}.");
            }

            if (fleet == null)
            {
                throw new ArgumentNullException(nameof(fleet));
            }

            _fleet = new List<ShipType>(fleet).ToArray();
            if (_fleet.Length == 0)
            {
                throw new ArgumentException("Fleet must contain at least one ship.", nameof(fleet));
            }

            foreach (ShipType type in _fleet)
            {
                if (type == null)
                {
                    throw new ArgumentException("Fleet contains a null ship type.", nameof(fleet));
                }

                if (type.Length > gridSize)
                {
                    throw new ArgumentException($"{type} does not fit on a {gridSize}x{gridSize} grid.", nameof(fleet));
                }
            }

            GridSize = gridSize;
            ShipsMayTouch = shipsMayTouch;
            ExtraShotOnHit = extraShotOnHit;
        }

        /// <summary>10x10, fleet 5-4-3-3-2, no touching, extra shot after a hit.</summary>
        public static RulesSettings Default => new RulesSettings(10, ShipType.DefaultFleet, false, true);

        public int GridSize { get; }
        public IReadOnlyList<ShipType> Fleet => _fleet;
        public bool ShipsMayTouch { get; }
        public bool ExtraShotOnHit { get; }

        public int TotalShipCells
        {
            get
            {
                int total = 0;
                foreach (ShipType type in _fleet)
                {
                    total += type.Length;
                }

                return total;
            }
        }
    }
}
