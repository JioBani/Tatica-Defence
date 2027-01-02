using NUnit.Framework;
using Tatica.Battle.Units.Domain;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Tatica.Tests.Editor.Battle.Units.Domain
{
    /// <summary>한 능력치의 합산 순서와 출처별 수정자를 검사한다. 범위 제한이 끼어들지 않는 단위를 쓴다.</summary>
    public class UnitStatTests
    {
        private UnitStat _stat;

        [SetUp]
        public void SetUp()
        {
            _stat = new UnitStat(new UnitStatMetadata(StatUnit.Float, 0f, float.PositiveInfinity, 0f));
            _stat.SetBaseValue(100f);
        }

        [Test]
        public void CurrentValue_BeforeBaseValue_IsZero()
        {
            var stat = new UnitStat(UnitStatMetadataCatalog.Get(UnitStatKind.MaxHealth));

            Assert.That(stat.CurrentValue, Is.Zero);
        }

        [Test]
        public void SetBaseValue_NoModifiers_IsCurrentValue()
        {
            Assert.That(_stat.BaseValue, Is.EqualTo(100f));
            Assert.That(_stat.CurrentValue, Is.EqualTo(100f));
        }

        [Test]
        public void SetModifier_Flat_AddsToBase()
        {
            SetFlat(new StatModifierSource(), 20f);

            Assert.That(_stat.CurrentValue, Is.EqualTo(120f));
        }

        [Test]
        public void SetModifier_PercentBeforeFlat_AppliesFlatSumFirst()
        {
            SetPercent(new StatModifierSource(), 0.3f);
            SetFlat(new StatModifierSource(), 20f);

            // (100 + 20) × 1.3. 추가한 순서는 결과를 바꾸지 않는다.
            Assert.That(_stat.CurrentValue, Is.EqualTo(156f).Within(0.01f));
        }

        [Test]
        public void SetModifier_SeveralPercents_SumsInsteadOfMultiplying()
        {
            SetPercent(new StatModifierSource(), 0.3f);
            SetPercent(new StatModifierSource(), 0.2f);

            Assert.That(_stat.CurrentValue, Is.EqualTo(150f).Within(0.01f));
        }

        [Test]
        public void SetModifier_SameSource_ReplacesPrevious()
        {
            var source = new StatModifierSource();
            SetFlat(source, 20f);

            SetPercent(source, 0.5f);

            Assert.That(_stat.CurrentValue, Is.EqualTo(150f));
        }

        [Test]
        public void RemoveModifier_OneOfTwoSources_KeepsOther()
        {
            var removed = new StatModifierSource();
            SetFlat(removed, 20f);
            SetFlat(new StatModifierSource(), 30f);

            _stat.RemoveModifier(removed);

            Assert.That(_stat.CurrentValue, Is.EqualTo(130f));
        }

        [Test]
        public void SetBaseValue_WithModifier_KeepsModifier()
        {
            SetPercent(new StatModifierSource(), 0.5f);

            _stat.SetBaseValue(200f);

            Assert.That(_stat.CurrentValue, Is.EqualTo(300f));
        }

        [Test]
        public void Reset_WithModifiers_StartsFromBase()
        {
            SetFlat(new StatModifierSource(), 50f);
            SetPercent(new StatModifierSource(), 0.5f);

            _stat.Reset(80f);

            Assert.That(_stat.CurrentValue, Is.EqualTo(80f));
        }

        private void SetFlat(StatModifierSource source, float value)
        {
            _stat.SetModifier(new StatModifier(source, StatModifierType.Flat, value));
        }

        private void SetPercent(StatModifierSource source, float value)
        {
            _stat.SetModifier(new StatModifier(source, StatModifierType.Percent, value));
        }
    }
}
