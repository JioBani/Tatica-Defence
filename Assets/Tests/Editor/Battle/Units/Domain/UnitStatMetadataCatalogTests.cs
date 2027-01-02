using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tatica.Battle.Units.Domain;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Tatica.Tests.Editor.Battle.Units.Domain
{
    /// <summary>종류별 단위, 범위와 기본값이 요구사항 표와 같고 최종값에 적용되는지 검사한다.</summary>
    public class UnitStatMetadataCatalogTests
    {
        [TestCaseSource(nameof(DefinitionCases))]
        public void Get_EachKind_MatchesRequirement(
            UnitStatKind kind, StatUnit unit, float min, float max, float defaultValue)
        {
            UnitStatMetadata metadata = UnitStatMetadataCatalog.Get(kind);

            Assert.That(metadata.Unit, Is.EqualTo(unit), "단위");
            Assert.That(metadata.Min, Is.EqualTo(min), "하한");
            Assert.That(metadata.Max, Is.EqualTo(max), "상한");
            Assert.That(metadata.Default, Is.EqualTo(defaultValue), "기본값");
        }

        private static IEnumerable<TestCaseData> DefinitionCases()
        {
            const float unlimited = float.PositiveInfinity;
            yield return new TestCaseData(UnitStatKind.MaxHealth, StatUnit.Integer, 1f, unlimited, 1f);
            yield return new TestCaseData(UnitStatKind.Attack, StatUnit.Integer, 0f, unlimited, 0f);
            yield return new TestCaseData(UnitStatKind.Defense, StatUnit.Percent, 0f, 0.95f, 0f);
            yield return new TestCaseData(UnitStatKind.AttackSpeed, StatUnit.Float, 0.1f, unlimited, 0.1f);
            yield return new TestCaseData(UnitStatKind.AttackRange, StatUnit.Float, 0f, unlimited, 0f);
            yield return new TestCaseData(UnitStatKind.MoveSpeed, StatUnit.Float, 0f, unlimited, 0f);
            yield return new TestCaseData(UnitStatKind.CriticalChance, StatUnit.Percent, 0f, 1f, 0f);
            yield return new TestCaseData(UnitStatKind.CriticalDamageMultiplier, StatUnit.Multiplier, 1f, unlimited, 1.5f);
            yield return new TestCaseData(UnitStatKind.CooldownReduction, StatUnit.Percent, 0f, 0.9f, 0f);
            yield return new TestCaseData(UnitStatKind.DamageDealtIncrease, StatUnit.Percent, 0f, unlimited, 0f);
        }

        [Test]
        public void Get_UndefinedKind_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => UnitStatMetadataCatalog.Get((UnitStatKind)2));
        }

        [TestCase(UnitStatKind.Defense, 0.99f, 0.95f)]
        [TestCase(UnitStatKind.CooldownReduction, 0.95f, 0.9f)]
        [TestCase(UnitStatKind.CriticalChance, 1.5f, 1f)]
        [TestCase(UnitStatKind.CriticalDamageMultiplier, 0.5f, 1f)]
        [TestCase(UnitStatKind.AttackSpeed, 0.05f, 0.1f)]
        [TestCase(UnitStatKind.MaxHealth, 0f, 1f)]
        [TestCase(UnitStatKind.Attack, -5f, 0f)]
        [TestCase(UnitStatKind.Defense, -0.1f, 0f)]
        public void Normalize_OutsideRange_ReturnsNearestLimit(UnitStatKind kind, float raw, float expected)
        {
            Assert.That(UnitStatMetadataCatalog.Get(kind).Normalize(raw), Is.EqualTo(expected));
        }

        [TestCase(10.4f, 10f)]
        [TestCase(10.6f, 11f)]
        [TestCase(10.5f, 10f)]
        [TestCase(11.5f, 12f)]
        public void Normalize_IntegerUnit_RoundsHalfToEven(float raw, float expected)
        {
            Assert.That(UnitStatMetadataCatalog.Get(UnitStatKind.Attack).Normalize(raw), Is.EqualTo(expected));
        }

        [Test]
        public void Normalize_FloatUnit_KeepsFraction()
        {
            Assert.That(UnitStatMetadataCatalog.Get(UnitStatKind.AttackSpeed).Normalize(1.25f), Is.EqualTo(1.25f));
        }

        [Test]
        public void Metadata_MaxBelowMin_Throws()
        {
            Assert.Throws<ArgumentException>(() => new UnitStatMetadata(StatUnit.Float, 1f, 0f, 0f));
        }
    }
}
