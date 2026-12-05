using System;
using System.Linq;
using FleetDuel.Core;
using NUnit.Framework;

namespace FleetDuel.Tests.EditMode
{
    public class RandomFleetGeneratorTests
    {
        private static string Describe(FleetLayout layout) => string.Join(";", layout.Ships.Select(s => s.ToString()));

        [Test]
        public void SameSeed_GivesTheSameLayout()
        {
            RulesSettings rules = RulesSettings.Default;
            Assert.AreEqual(Describe(RandomFleetGenerator.Generate(rules, 1234)), Describe(RandomFleetGenerator.Generate(rules, 1234)));
        }

        [Test]
        public void DifferentSeeds_GiveDifferentLayouts()
        {
            RulesSettings rules = RulesSettings.Default;
            Assert.AreNotEqual(Describe(RandomFleetGenerator.Generate(rules, 1)), Describe(RandomFleetGenerator.Generate(rules, 2)));
        }

        [Test]
        public void GeneratedLayouts_AreAlwaysValid([Values(false, true)] bool shipsMayTouch)
        {
            var rules = new RulesSettings(10, ShipType.DefaultFleet, shipsMayTouch, true);
            for (int seed = 0; seed < 200; seed++)
            {
                FleetLayout layout = RandomFleetGenerator.Generate(rules, seed);
                CollectionAssert.IsEmpty(PlacementValidator.Validate(rules, layout), $"seed {seed}");
            }
        }

        [Test]
        public void ImpossibleRules_Throw()
        {
            var rules = new RulesSettings(5, ShipType.DefaultFleet, false, true);
            Assert.Throws<InvalidOperationException>(() => RandomFleetGenerator.Generate(rules, 7));
        }
    }
}
