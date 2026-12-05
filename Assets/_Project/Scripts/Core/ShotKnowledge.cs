using System;
using System.Collections.Generic;

namespace FleetDuel.Core
{
    /// <summary>
    /// The shooter's view of the enemy grid, built only from shot results (never from the hidden layout).
    /// Used by bots and by the client-side battle view.
    /// </summary>
    public sealed class ShotKnowledge
    {
        private readonly CellKnowledge[,] _cells;
        private readonly List<Ship> _sunkShips = new List<Ship>();

        public ShotKnowledge(RulesSettings rules)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _cells = new CellKnowledge[rules.GridSize, rules.GridSize];
        }

        public RulesSettings Rules { get; }
        public int GridSize => Rules.GridSize;
        public IReadOnlyList<Ship> SunkShips => _sunkShips;
        public int ShotsFired { get; private set; }
        public int Hits { get; private set; }

        public CellKnowledge this[Coord cell] => _cells[cell.X, cell.Y];

        /// <summary>A cell is worth shooting when nothing is known about it yet.</summary>
        public bool CanTarget(Coord cell) => cell.IsInside(GridSize) && _cells[cell.X, cell.Y] == CellKnowledge.Unknown;

        /// <summary>Fleet ship types not yet sunk (as a multiset).</summary>
        public IReadOnlyList<ShipType> RemainingShipTypes()
        {
            var remaining = new List<ShipType>(Rules.Fleet);
            foreach (Ship ship in _sunkShips)
            {
                remaining.Remove(ship.Type);
            }

            return remaining;
        }

        public void Apply(ShotResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (!result.IsNewShot)
            {
                return;
            }

            ShotsFired++;
            Coord target = result.Target;
            switch (result.Kind)
            {
                case ShotResultKind.Miss:
                    _cells[target.X, target.Y] = CellKnowledge.Miss;
                    break;
                case ShotResultKind.Hit:
                    Hits++;
                    _cells[target.X, target.Y] = CellKnowledge.Hit;
                    break;
                case ShotResultKind.Sunk:
                    Hits++;
                    _sunkShips.Add(result.SunkShip);
                    foreach (Coord cell in result.SunkShip.Cells)
                    {
                        _cells[cell.X, cell.Y] = CellKnowledge.Sunk;
                    }

                    foreach (Coord cell in result.SurroundingCells)
                    {
                        if (_cells[cell.X, cell.Y] == CellKnowledge.Unknown)
                        {
                            _cells[cell.X, cell.Y] = CellKnowledge.Cleared;
                        }
                    }

                    break;
            }
        }

        public List<Coord> GetCells(CellKnowledge state)
        {
            var result = new List<Coord>();
            for (int y = 0; y < GridSize; y++)
            {
                for (int x = 0; x < GridSize; x++)
                {
                    if (_cells[x, y] == state)
                    {
                        result.Add(new Coord(x, y));
                    }
                }
            }

            return result;
        }
    }
}
