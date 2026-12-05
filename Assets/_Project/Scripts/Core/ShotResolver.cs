using System;

namespace FleetDuel.Core
{
    /// <summary>Applies a shot to a board.</summary>
    public static class ShotResolver
    {
        /// <summary>
        /// Fires at <paramref name="target"/>. Out-of-bounds shots are Invalid and repeated shots are AlreadyShot;
        /// neither changes the board.
        /// </summary>
        public static ShotResult Fire(Board board, Coord target)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (!target.IsInside(board.Rules.GridSize))
            {
                return ShotResult.Invalid(target);
            }

            if (board.HasBeenShot(target))
            {
                return ShotResult.AlreadyShot(target);
            }

            Ship ship = board.RecordShot(target);
            if (ship == null)
            {
                return ShotResult.Miss(target);
            }

            if (!board.IsSunk(ship))
            {
                return ShotResult.Hit(target);
            }

            var surrounding = board.Rules.ShipsMayTouch ? null : ship.GetSurroundingCells(board.Rules.GridSize);
            return ShotResult.Sunk(target, ship, surrounding);
        }
    }
}
