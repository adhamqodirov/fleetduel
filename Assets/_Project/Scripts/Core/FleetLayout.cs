using System;
using System.Collections.Generic;

namespace FleetDuel.Core
{
    /// <summary>An immutable set of placed ships submitted by one player. May be invalid; see <see cref="PlacementValidator"/>.</summary>
    public sealed class FleetLayout
    {
        private readonly Ship[] _ships;

        public FleetLayout(IEnumerable<Ship> ships)
        {
            if (ships == null)
            {
                throw new ArgumentNullException(nameof(ships));
            }

            _ships = new List<Ship>(ships).ToArray();
            foreach (Ship ship in _ships)
            {
                if (ship == null)
                {
                    throw new ArgumentException("Layout contains a null ship.", nameof(ships));
                }
            }
        }

        public IReadOnlyList<Ship> Ships => _ships;
        public int Count => _ships.Length;
    }
}
