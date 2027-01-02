using NUnit.Framework;
using Tatica.Battle.Synergies.Domain;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Synergies;

namespace Tatica.Tests.Editor.Battle.Synergies.Domain
{
    /// <summary>단계 판정과 배치 구성을 세는 규칙을 검사한다.</summary>
    public class SynergyCompositionTests
    {
        private static readonly SynergyDefinition Synergy = new SynergyDefinition(1, "시험", "Plain", new[] { 2, 4 });
        private static readonly SynergyDefinition Other = new SynergyDefinition(2, "다른 시험", "Plain", new[] { 2 });

        [TestCase(0, -1)]
        [TestCase(1, -1)]
        [TestCase(2, 0)]
        [TestCase(3, 0)]
        [TestCase(4, 1)]
        [TestCase(9, 1)]
        public void FindActiveIndex_Count_ReturnsHighestReachedTier(int count, int expected)
        {
            Assert.That(SynergyTierRule.FindActiveIndex(Synergy.RequiredCounts, count), Is.EqualTo(expected));
        }

        [Test]
        public void FindActiveIndex_NoTiers_ReturnsInactive()
        {
            Assert.That(SynergyTierRule.FindActiveIndex(new int[0], 10), Is.EqualTo(SynergyTierRule.InactiveIndex));
        }

        [TestCase(0, 2)]
        [TestCase(2, 2)]
        [TestCase(4, 2)]
        public void Definition_RequiredCountsNotIncreasing_Throws(int first, int second)
        {
            Assert.That(() => new SynergyDefinition(1, "시험", "Plain", new[] { first, second }), Throws.ArgumentException);
        }

        [Test]
        public void CountUnitTypes_SameUnitTwice_CountsOnce()
        {
            var composition = new SynergyComposition();
            composition.Deploy(new UnitSpawnId(1), 10, new[] { Synergy });
            composition.Deploy(new UnitSpawnId(2), 10, new[] { Synergy });
            composition.Deploy(new UnitSpawnId(3), 20, new[] { Synergy, Other });

            Assert.That(composition.CountUnitTypes(Synergy), Is.EqualTo(2));
            Assert.That(composition.CountUnitTypes(Other), Is.EqualTo(1));
            Assert.That(composition.Units, Has.Count.EqualTo(3));
        }

        [Test]
        public void Withdraw_OneOfSameUnits_KeepsCountUntilLastLeaves()
        {
            var composition = new SynergyComposition();
            composition.Deploy(new UnitSpawnId(1), 10, new[] { Synergy });
            composition.Deploy(new UnitSpawnId(2), 10, new[] { Synergy });

            composition.Withdraw(new UnitSpawnId(1));
            Assert.That(composition.CountUnitTypes(Synergy), Is.EqualTo(1));

            composition.Withdraw(new UnitSpawnId(2));
            Assert.That(composition.CountUnitTypes(Synergy), Is.Zero);
        }

        [Test]
        public void Deploy_SameSpawnAgain_KeepsOneUnit()
        {
            var composition = new SynergyComposition();
            composition.Deploy(new UnitSpawnId(1), 10, new[] { Synergy });
            composition.Deploy(new UnitSpawnId(1), 10, new[] { Synergy });

            Assert.That(composition.Units, Has.Count.EqualTo(1));
        }

        [Test]
        public void Deploy_UnitNotSpawned_Throws()
        {
            Assert.That(() => new SynergyComposition().Deploy(UnitSpawnId.None, 10, new[] { Synergy }), Throws.ArgumentException);
        }

        [Test]
        public void HoldForCombat_ChangesDuringCombat_AppearAfterRelease()
        {
            var composition = new SynergyComposition();
            composition.Deploy(new UnitSpawnId(1), 10, new[] { Synergy });
            composition.HoldForCombat();

            composition.Withdraw(new UnitSpawnId(1));
            composition.Deploy(new UnitSpawnId(2), 20, new[] { Other });

            Assert.That(composition.HasSynergy(new UnitSpawnId(1), Synergy), Is.True);
            Assert.That(composition.CountUnitTypes(Other), Is.Zero);

            composition.ReleaseAfterCombat();

            Assert.That(composition.CountUnitTypes(Synergy), Is.Zero);
            Assert.That(composition.CountUnitTypes(Other), Is.EqualTo(1));
        }
    }
}
