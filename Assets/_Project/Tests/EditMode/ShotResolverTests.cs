using System.Linq;
using FleetDuel.Core;
using NUnit.Framework;
using static FleetDuel.Tests.EditMode.TestFleets;

namespace FleetDuel.Tests.EditMode
{
    public class ShotResolverTests
    {
        [Test]
        public void Water_IsMiss()
        {
            Board board = DefaultBoard();
            ShotResult result = ShotResolver.Fire(board, C(9, 9));
            Assert.AreEqual(ShotResultKind.Miss, result.Kind);
            Assert.IsFalse(result.IsHit);
            Assert.IsTrue(board.HasBeenShot(C(9, 9)));
            Assert.AreEqual(1, board.ShotCount);
        }

        [Test]
        public void ShipCell_IsHit()
        {
            Board board = DefaultBoard();
            ShotResult result = ShotResolver.Fire(board, C(2, 0));
            Assert.AreEqual(ShotResultKind.Hit, result.Kind);
            Assert.IsTrue(result.IsHit);
            Assert.IsNull(result.SunkShip);
            Assert.AreEqual(1, board.HitCount);
        }

        [Test]
        public void LastCellOfShip_IsSunk_WithShipAndSurroundingCells()
        {
            Board board = DefaultBoard();
            Assert.AreEqual(ShotResultKind.Hit, ShotResolver.Fire(board, C(1, 8)).Kind);
            ShotResult result = ShotResolver.Fire(board, C(0, 8));

            Assert.AreEqual(ShotResultKind.Sunk, result.Kind);
            Assert.AreEqual(ShipType.Destroyer, result.SunkShip.Type);
            Assert.IsTrue(board.IsSunk(result.SunkShip));
            Assert.AreEqual(1, board.SunkCount);

            // Destroyer A9-B9 → neighbours A8-C8, C9, A10-C10.
            var expected = new[] { C(0, 7), C(1, 7), C(2, 7), C(2, 8), C(0, 9), C(1, 9), C(2, 9) };
            CollectionAssert.AreEquivalent(expected, result.SurroundingCells);
            Assert.IsFalse(result.SurroundingCells.Any(board.HasBeenShot), "surrounding cells are not recorded as shots");
        }

        [Test]
        public void Sunk_HasNoSurroundingCells_WhenTouchingIsAllowed()
        {
            var rules = new RulesSettings(10, ShipType.DefaultFleet, shipsMayTouch: true, extraShotOnHit: true);
            Board board = DefaultBoard(rules);
            ShotResolver.Fire(board, C(0, 8));
            ShotResult result = ShotResolver.Fire(board, C(1, 8));
            Assert.AreEqual(ShotResultKind.Sunk, result.Kind);
            CollectionAssert.IsEmpty(result.SurroundingCells);
        }

        [Test]
        public void RepeatedMiss_IsAlreadyShot_AndChangesNothing()
        {
            Board board = DefaultBoard();
            ShotResolver.Fire(board, C(9, 9));
            ShotResult result = ShotResolver.Fire(board, C(9, 9));
            Assert.AreEqual(ShotResultKind.AlreadyShot, result.Kind);
            Assert.IsFalse(result.IsNewShot);
            Assert.AreEqual(1, board.ShotCount);
        }

        [Test]
        public void RepeatedHit_IsAlreadyShot_AndDoesNotSinkTheShip()
        {
            Board board = DefaultBoard();
            ShotResolver.Fire(board, C(0, 8));
            ShotResult result = ShotResolver.Fire(board, C(0, 8));
            Assert.AreEqual(ShotResultKind.AlreadyShot, result.Kind);
            Assert.AreEqual(1, board.HitCount);
            Assert.AreEqual(0, board.SunkCount);
        }

        [TestCase(-1, 0)]
        [TestCase(10, 0)]
        [TestCase(0, 10)]
        public void OutOfBounds_IsInvalid(int x, int y)
        {
            Board board = DefaultBoard();
            ShotResult result = ShotResolver.Fire(board, C(x, y));
            Assert.AreEqual(ShotResultKind.Invalid, result.Kind);
            Assert.AreEqual(0, board.ShotCount);
        }

        [Test]
        public void AllShipsSunk_AfterEveryShipCellIsHit()
        {
            Board board = DefaultBoard();
            Coord[] cells = board.Ships.SelectMany(s => s.Cells).ToArray();
            for (int i = 0; i < cells.Length; i++)
            {
                Assert.IsFalse(board.AllShipsSunk);
                ShotResolver.Fire(board, cells[i]);
            }

            Assert.IsTrue(board.AllShipsSunk);
            Assert.AreEqual(RulesSettings.Default.TotalShipCells, board.HitCount);
        }

        [Test]
        public void Board_RejectsInvalidLayout()
        {
            var ships = DefaultShips();
            ships.RemoveAt(0);
            Assert.Throws<System.ArgumentException>(() => new Board(RulesSettings.Default, new FleetLayout(ships)));
        }
    }
}
