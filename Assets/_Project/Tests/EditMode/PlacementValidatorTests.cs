using System.Collections.Generic;
using System.Linq;
using FleetDuel.Core;
using NUnit.Framework;
using static FleetDuel.Tests.EditMode.TestFleets;

namespace FleetDuel.Tests.EditMode
{
    public class PlacementValidatorTests
    {
        private readonly RulesSettings _rules = RulesSettings.Default;

        private static IReadOnlyList<PlacementError> Validate(RulesSettings rules, List<Ship> ships) =>
            PlacementValidator.Validate(rules, new FleetLayout(ships));

        private static bool HasError(IReadOnlyList<PlacementError> errors, PlacementErrorKind kind) =>
            errors.Any(e => e.Kind == kind);

        [Test]
        public void DefaultLayout_IsValid()
        {
            CollectionAssert.IsEmpty(Validate(_rules, DefaultShips()));
        }

        [Test]
        public void ShipPastRightEdge_IsOutOfBounds()
        {
            List<Ship> ships = DefaultShips();
            ships[0] = H(ShipType.Carrier, 5, 0); // F1-J1 fits
            CollectionAssert.IsEmpty(Validate(_rules, ships));

            ships[0] = H(ShipType.Carrier, 6, 0); // G1-K1 does not
            IReadOnlyList<PlacementError> errors = Validate(_rules, ships);
            Assert.IsTrue(HasError(errors, PlacementErrorKind.OutOfBounds));
            Assert.AreEqual(0, errors.First(e => e.Kind == PlacementErrorKind.OutOfBounds).ShipIndex);
        }

        [Test]
        public void ShipPastBottomEdge_IsOutOfBounds()
        {
            List<Ship> ships = DefaultShips();
            ships[4] = V(ShipType.Destroyer, 9, 9);
            Assert.IsTrue(HasError(Validate(_rules, ships), PlacementErrorKind.OutOfBounds));
        }

        [Test]
        public void NegativeOrigin_IsOutOfBounds()
        {
            List<Ship> ships = DefaultShips();
            ships[4] = H(ShipType.Destroyer, -1, 9);
            Assert.IsTrue(HasError(Validate(_rules, ships), PlacementErrorKind.OutOfBounds));
        }

        [Test]
        public void OverlappingShips_AreRejected()
        {
            List<Ship> ships = DefaultShips();
            ships[4] = V(ShipType.Destroyer, 2, 4); // crosses the cruiser at C5
            IReadOnlyList<PlacementError> errors = Validate(_rules, ships);
            PlacementError overlap = errors.Single(e => e.Kind == PlacementErrorKind.Overlap);
            Assert.AreEqual(new Coord(2, 4), overlap.Cell);
        }

        [Test]
        public void OrthogonallyAdjacentShips_AreTouching()
        {
            List<Ship> ships = DefaultShips();
            ships[4] = H(ShipType.Destroyer, 3, 4); // directly right of the cruiser A5-C5
            Assert.IsTrue(HasError(Validate(_rules, ships), PlacementErrorKind.Touching));
        }

        [Test]
        public void DiagonallyAdjacentShips_AreTouching()
        {
            List<Ship> ships = DefaultShips();
            ships[4] = H(ShipType.Destroyer, 3, 5); // D6 touches C5 corner-to-corner
            Assert.IsTrue(HasError(Validate(_rules, ships), PlacementErrorKind.Touching));
        }

        [Test]
        public void ShipsOneCellApart_AreValid()
        {
            List<Ship> ships = DefaultShips();
            ships[4] = H(ShipType.Destroyer, 4, 4); // E5-F5, with D5 as the gap after the cruiser A5-C5
            CollectionAssert.IsEmpty(Validate(_rules, ships));
        }

        [Test]
        public void TouchingShips_AreValid_WhenRulesAllowTouching()
        {
            var rules = new RulesSettings(10, ShipType.DefaultFleet, shipsMayTouch: true, extraShotOnHit: true);
            List<Ship> ships = DefaultShips();
            ships[4] = H(ShipType.Destroyer, 3, 5);
            CollectionAssert.IsEmpty(Validate(rules, ships));
        }

        [Test]
        public void OverlappingShips_AreRejected_EvenWhenTouchingIsAllowed()
        {
            var rules = new RulesSettings(10, ShipType.DefaultFleet, shipsMayTouch: true, extraShotOnHit: true);
            List<Ship> ships = DefaultShips();
            ships[4] = V(ShipType.Destroyer, 2, 4);
            Assert.IsTrue(HasError(Validate(rules, ships), PlacementErrorKind.Overlap));
        }

        [Test]
        public void MissingShip_IsReported()
        {
            List<Ship> ships = DefaultShips();
            ships.RemoveAt(4);
            PlacementError error = Validate(_rules, ships).Single();
            Assert.AreEqual(PlacementErrorKind.MissingShip, error.Kind);
            Assert.AreEqual(ShipType.Destroyer, error.ShipType);
        }

        [Test]
        public void ExtraShip_IsUnexpected()
        {
            List<Ship> ships = DefaultShips();
            ships.Add(H(ShipType.Destroyer, 6, 8));
            PlacementError error = Validate(_rules, ships).Single();
            Assert.AreEqual(PlacementErrorKind.UnexpectedShip, error.Kind);
            Assert.AreEqual(5, error.ShipIndex);
        }

        [Test]
        public void UnknownShipType_IsUnexpected_AndFleetShipIsMissing()
        {
            List<Ship> ships = DefaultShips();
            ships[4] = H(new ShipType("raft", "Raft", 1), 0, 8);
            IReadOnlyList<PlacementError> errors = Validate(_rules, ships);
            Assert.IsTrue(HasError(errors, PlacementErrorKind.UnexpectedShip));
            Assert.IsTrue(HasError(errors, PlacementErrorKind.MissingShip));
        }

        [Test]
        public void SpoofedShipLength_IsUnexpected()
        {
            List<Ship> ships = DefaultShips();
            ships[0] = H(new ShipType("carrier", "Carrier", 1), 0, 0); // same id, wrong length
            Assert.IsTrue(HasError(Validate(_rules, ships), PlacementErrorKind.UnexpectedShip));
        }

        [Test]
        public void CanPlace_ChecksBoundsOverlapAndTouching()
        {
            List<Ship> placed = DefaultShips().Take(1).ToList(); // carrier A1-E1

            Assert.IsTrue(PlacementValidator.CanPlace(_rules, placed, H(ShipType.Destroyer, 0, 2)));
            Assert.IsFalse(PlacementValidator.CanPlace(_rules, placed, H(ShipType.Destroyer, 0, 1)), "touching");
            Assert.IsFalse(PlacementValidator.CanPlace(_rules, placed, H(ShipType.Destroyer, 5, 1)), "diagonal touch");
            Assert.IsFalse(PlacementValidator.CanPlace(_rules, placed, V(ShipType.Destroyer, 2, 0)), "overlap");
            Assert.IsFalse(PlacementValidator.CanPlace(_rules, placed, H(ShipType.Destroyer, 9, 5)), "out of bounds");
            Assert.IsTrue(PlacementValidator.CanPlace(_rules, placed, H(ShipType.Destroyer, 6, 1)));
        }

        [Test]
        public void CanPlace_IgnoresTheCandidateItself()
        {
            List<Ship> placed = DefaultShips();
            Assert.IsTrue(PlacementValidator.CanPlace(_rules, placed, placed[2]));
        }
    }
}
