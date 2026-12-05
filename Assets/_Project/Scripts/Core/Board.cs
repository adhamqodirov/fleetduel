using System;
using System.Collections.Generic;

namespace FleetDuel.Core
{
    /// <summary>One player's grid: their ships plus the shots they have received.</summary>
    public sealed class Board
    {
        private readonly Ship[] _ships;
        private readonly int[] _hitsPerShip;
        private readonly Dictionary<Coord, int> _shipIndexByCell = new Dictionary<Coord, int>();
        private readonly HashSet<Coord> _shots = new HashSet<Coord>();
        private readonly List<Coord> _shotOrder = new List<Coord>();
        private int _sunkCount;
        private int _hitCount;

        /// <exception cref="ArgumentException">The layout is not valid for <paramref name="rules"/>.</exception>
        public Board(RulesSettings rules, FleetLayout layout)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            IReadOnlyList<PlacementError> errors = PlacementValidator.Validate(rules, layout);
            if (errors.Count > 0)
            {
                throw new ArgumentException("Invalid fleet layout: " + string.Join(" ", errors), nameof(layout));
            }

            _ships = new Ship[layout.Count];
            _hitsPerShip = new int[layout.Count];
            for (int i = 0; i < layout.Count; i++)
            {
                _ships[i] = layout.Ships[i];
                foreach (Coord cell in _ships[i].Cells)
                {
                    _shipIndexByCell[cell] = i;
                }
            }
        }

        public RulesSettings Rules { get; }
        public IReadOnlyList<Ship> Ships => _ships;

        /// <summary>Received shots in the order they were fired.</summary>
        public IReadOnlyList<Coord> Shots => _shotOrder;

        public int ShotCount => _shots.Count;
        public int HitCount => _hitCount;
        public int SunkCount => _sunkCount;
        public int RemainingShips => _ships.Length - _sunkCount;
        public bool AllShipsSunk => _sunkCount == _ships.Length;

        public bool HasBeenShot(Coord cell) => _shots.Contains(cell);

        /// <summary>Ship occupying the cell, or null for water.</summary>
        public Ship ShipAt(Coord cell) => _shipIndexByCell.TryGetValue(cell, out int index) ? _ships[index] : null;

        public bool IsSunk(Ship ship)
        {
            int index = Array.IndexOf(_ships, ship);
            if (index < 0)
            {
                throw new ArgumentException("Ship is not on this board.", nameof(ship));
            }

            return _hitsPerShip[index] >= ship.Length;
        }

        /// <summary>Records a new in-bounds shot. Returns the ship hit, or null on a miss. Called by <see cref="ShotResolver"/>.</summary>
        internal Ship RecordShot(Coord cell)
        {
            _shots.Add(cell);
            _shotOrder.Add(cell);
            if (!_shipIndexByCell.TryGetValue(cell, out int index))
            {
                return null;
            }

            _hitCount++;
            _hitsPerShip[index]++;
            if (_hitsPerShip[index] == _ships[index].Length)
            {
                _sunkCount++;
            }

            return _ships[index];
        }
    }
}
