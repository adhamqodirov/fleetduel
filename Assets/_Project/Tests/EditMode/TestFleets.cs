using System.Collections.Generic;
using FleetDuel.Core;

namespace FleetDuel.Tests.EditMode
{
    /// <summary>Shared fixtures: a known valid default layout and shorthand builders.</summary>
    internal static class TestFleets
    {
        public static Ship H(ShipType type, int x, int y) => new Ship(type, new Coord(x, y), Orientation.Horizontal);

        public static Ship V(ShipType type, int x, int y) => new Ship(type, new Coord(x, y), Orientation.Vertical);

        public static Coord C(int x, int y) => new Coord(x, y);

        /// <summary>
        /// All ships horizontal at x = 0 on rows 0, 2, 4, 6, 8: Carrier A1-E1, Battleship A3-D3, Cruiser A5-C5,
        /// Submarine A7-C7, Destroyer A9-B9.
        /// </summary>
        public static List<Ship> DefaultShips() => new List<Ship>
        {
            H(ShipType.Carrier, 0, 0),
            H(ShipType.Battleship, 0, 2),
            H(ShipType.Cruiser, 0, 4),
            H(ShipType.Submarine, 0, 6),
            H(ShipType.Destroyer, 0, 8)
        };

        public static FleetLayout DefaultLayout() => new FleetLayout(DefaultShips());

        public static Board DefaultBoard(RulesSettings rules = null) =>
            new Board(rules ?? RulesSettings.Default, DefaultLayout());

        /// <summary>Rules with a single destroyer, for short matches.</summary>
        public static RulesSettings SingleDestroyerRules(bool extraShotOnHit = true) =>
            new RulesSettings(10, new[] { ShipType.Destroyer }, false, extraShotOnHit);

        public static Board SingleDestroyerBoard(RulesSettings rules, int x, int y) =>
            new Board(rules, new FleetLayout(new[] { H(ShipType.Destroyer, x, y) }));
    }
}
