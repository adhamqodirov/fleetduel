using FleetDuel.Core;
using NUnit.Framework;

namespace FleetDuel.Tests.EditMode
{
    public class CoordTests
    {
        [Test]
        public void Equality_UsesValue()
        {
            Assert.AreEqual(new Coord(2, 6), new Coord(2, 6));
            Assert.IsTrue(new Coord(2, 6) == new Coord(2, 6));
            Assert.IsTrue(new Coord(2, 6) != new Coord(6, 2));
            Assert.AreEqual(new Coord(2, 6).GetHashCode(), new Coord(2, 6).GetHashCode());
        }

        [TestCase(0, 0, "A1")]
        [TestCase(2, 6, "C7")]
        [TestCase(9, 9, "J10")]
        public void ToString_And_TryParse_RoundTrip(int x, int y, string text)
        {
            Assert.AreEqual(text, new Coord(x, y).ToString());
            Assert.IsTrue(Coord.TryParse(text.ToLowerInvariant(), out Coord parsed));
            Assert.AreEqual(new Coord(x, y), parsed);
        }

        [TestCase("")]
        [TestCase("7C")]
        [TestCase("C0")]
        [TestCase("C")]
        public void TryParse_RejectsGarbage(string text)
        {
            Assert.IsFalse(Coord.TryParse(text, out _));
        }

        [Test]
        public void IsInside_ChecksGridBounds()
        {
            Assert.IsTrue(new Coord(0, 0).IsInside(10));
            Assert.IsTrue(new Coord(9, 9).IsInside(10));
            Assert.IsFalse(new Coord(10, 0).IsInside(10));
            Assert.IsFalse(new Coord(0, -1).IsInside(10));
        }
    }
}
