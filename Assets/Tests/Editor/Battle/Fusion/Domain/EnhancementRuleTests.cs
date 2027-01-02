using NUnit.Framework;
using Tatica.Battle.Fusion.Domain;
using Tatica.Battle.Fusion.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Tests.Editor.Battle.Fusion.Domain
{
    /// <summary>강화할 수 있는 재료와 대상, 강화량을 검사한다.</summary>
    public class EnhancementRuleTests
    {
        private readonly EnhancementRule _rule = new EnhancementRule();

        [TestCase(2, 3, 1)]
        [TestCase(3, 3, 2)]
        [TestCase(1, 3, 0)]
        [TestCase(2, 2, 0)]
        [TestCase(3, 2, 0)]
        public void GetAmount_SameDefinition_DependsOnStars(int materialStar, int targetStar, int expected)
        {
            var material = new FusionCandidate(new UnitSpawnId(1), 1, materialStar, 0);
            var target = new FusionCandidate(new UnitSpawnId(2), 1, targetStar, 1);

            Assert.That(_rule.GetAmount(material, target), Is.EqualTo(expected));
        }

        [Test]
        public void GetAmount_DifferentDefinition_ReturnsZero()
        {
            var material = new FusionCandidate(new UnitSpawnId(1), 1, 2, 0);
            var target = new FusionCandidate(new UnitSpawnId(2), 2, 3, 1);

            Assert.That(_rule.GetAmount(material, target), Is.Zero);
        }

        [Test]
        public void GetAmount_SameUnit_ReturnsZero()
        {
            var unit = new FusionCandidate(new UnitSpawnId(1), 1, 3, 0);

            Assert.That(_rule.GetAmount(unit, unit), Is.Zero);
        }
    }
}
