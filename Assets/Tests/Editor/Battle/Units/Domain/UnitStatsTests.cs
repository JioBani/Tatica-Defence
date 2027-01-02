using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tatica.Battle.Units.Domain;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Tatica.Tests.Editor.Battle.Units.Domain
{
    /// <summary>초기화, 승급, 강화, 수정자와 체력이 한 유닛에서 함께 맞는지 검사한다.</summary>
    public class UnitStatsTests
    {
        private UnitStats _stats;

        [SetUp]
        public void SetUp()
        {
            _stats = new UnitStats();
            _stats.Initialize(CreateTable(), star: 1, reinforcement: 0);
        }

        [Test]
        public void Initialize_StarAndReinforcement_ReadsSumAsStar()
        {
            _stats.Initialize(CreateTable(), star: 2, reinforcement: 1);

            Assert.That(_stats.Star, Is.EqualTo(2));
            Assert.That(_stats.Reinforcement, Is.EqualTo(1));
            Assert.That(Read(UnitStatKind.MaxHealth), Is.EqualTo(400f));
            Assert.That(_stats.Health, Is.EqualTo(400f));
        }

        [Test]
        public void Initialize_MissingAndZeroStats_UsesDefaultOnlyForMissing()
        {
            _stats.Initialize(new UnitStatTable(new Dictionary<UnitStatKind, StarValues>
            {
                [UnitStatKind.AttackRange] = new StarValues(new[] { 0f }, 0f),
                [UnitStatKind.CriticalDamageMultiplier] = new StarValues(new[] { 0f }, 0f),
            }), star: 1, reinforcement: 0);

            // 0으로 입력한 배수는 하한으로 올라가고, 입력하지 않은 배수만 기본값 1.5를 쓴다.
            Assert.That(Read(UnitStatKind.CriticalDamageMultiplier), Is.EqualTo(1f));
            Assert.That(Read(UnitStatKind.AttackRange), Is.Zero);
            Assert.That(Read(UnitStatKind.MaxHealth), Is.EqualTo(1f));

            _stats.Initialize(CreateTable(), star: 1, reinforcement: 0);
            Assert.That(Read(UnitStatKind.CriticalDamageMultiplier), Is.EqualTo(1.5f));
        }

        [Test]
        public void Initialize_Reused_ClearsModifiersAndDamage()
        {
            _stats.SetModifier(UnitStatKind.MaxHealth, Percent(new StatModifierSource(), 1f));
            _stats.SetModifier(UnitStatKind.Attack, Flat(new StatModifierSource(), 999f));
            _stats.TakeDamage(70f);

            _stats.Initialize(CreateTable(), star: 1, reinforcement: 0);

            Assert.That(Read(UnitStatKind.Attack), Is.EqualTo(50f));
            Assert.That(Read(UnitStatKind.MaxHealth), Is.EqualTo(100f));
            Assert.That(_stats.Health, Is.EqualTo(100f));
        }

        [Test]
        public void UpgradeStar_ReinforcedAndDamaged_ResetsReinforcementAndKeepsModifiers()
        {
            _stats.Reinforce(2);
            _stats.SetModifier(UnitStatKind.MaxHealth, Percent(new StatModifierSource(), 0.5f));
            _stats.TakeDamage(10f);

            _stats.UpgradeStar();

            Assert.That(_stats.Star, Is.EqualTo(2));
            Assert.That(_stats.Reinforcement, Is.Zero);
            Assert.That(Read(UnitStatKind.MaxHealth), Is.EqualTo(300f));
            Assert.That(_stats.Health, Is.EqualTo(300f));
        }

        [Test]
        public void Reinforce_BeyondTable_AddsExtraPerStepAndKeepsModifiers()
        {
            _stats.SetModifier(UnitStatKind.MaxHealth, Percent(new StatModifierSource(), 0.5f));
            _stats.TakeDamage(10f);

            _stats.Reinforce(4);

            // 1성 4강은 5단계다. 3성 400에서 두 단계 넘으므로 400 + 50 × 2.
            Assert.That(Read(UnitStatKind.MaxHealth), Is.EqualTo(750f));
            Assert.That(_stats.Health, Is.EqualTo(750f));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Reinforce_NotPositive_ThrowsWithoutChange(int amount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _stats.Reinforce(amount));
            Assert.That(_stats.Reinforcement, Is.Zero);
        }

        [Test]
        public void UpgradeStar_BeforeInitialize_ThrowsWithoutChange()
        {
            var stats = new UnitStats();

            Assert.Throws<InvalidOperationException>(stats.UpgradeStar);
            Assert.That(stats.Star, Is.EqualTo(1));
        }

        [Test]
        public void SetModifier_MaxHealthRaised_KeepsCurrentHealth()
        {
            _stats.TakeDamage(20f);

            _stats.SetModifier(UnitStatKind.MaxHealth, Percent(new StatModifierSource(), 0.5f));

            Assert.That(Read(UnitStatKind.MaxHealth), Is.EqualTo(150f));
            Assert.That(_stats.Health, Is.EqualTo(80f));
        }

        [Test]
        public void SetModifier_MaxHealthBelowCurrent_ReducesHealthToLimit()
        {
            _stats.SetModifier(UnitStatKind.MaxHealth, Flat(new StatModifierSource(), -60f));

            Assert.That(_stats.Health, Is.EqualTo(40f));
        }

        [Test]
        public void SetModifier_SameSourceRaisedAgain_DoesNotLoseHealthInBetween()
        {
            var source = new StatModifierSource();
            _stats.SetModifier(UnitStatKind.MaxHealth, Percent(source, 0.25f));
            _stats.RecoverFullHealth();

            _stats.SetModifier(UnitStatKind.MaxHealth, Percent(source, 0.4f));

            Assert.That(Read(UnitStatKind.MaxHealth), Is.EqualTo(140f));
            Assert.That(_stats.Health, Is.EqualTo(125f));
        }

        [Test]
        public void RemoveModifiers_OneSource_RemovesItFromEveryStatOnly()
        {
            var removed = new StatModifierSource();
            _stats.SetModifier(UnitStatKind.MaxHealth, Percent(removed, 1f));
            _stats.SetModifier(UnitStatKind.Attack, Flat(removed, 10f));
            _stats.SetModifier(UnitStatKind.Attack, Flat(new StatModifierSource(), 5f));
            _stats.RecoverFullHealth();

            _stats.RemoveModifiers(removed);

            Assert.That(Read(UnitStatKind.Attack), Is.EqualTo(55f));
            Assert.That(Read(UnitStatKind.MaxHealth), Is.EqualTo(100f));
            Assert.That(_stats.Health, Is.EqualTo(100f));
        }

        [Test]
        public void SetModifier_SignedValuesFromSeveralSources_SumsThenLimits()
        {
            foreach (float value in new[] { 30f, -10f })
            {
                _stats.SetModifier(UnitStatKind.Attack, Flat(new StatModifierSource(), value));
            }
            foreach (float value in new[] { 0.2f, 0.1f, -0.05f })
            {
                _stats.SetModifier(UnitStatKind.Attack, Percent(new StatModifierSource(), value));
            }
            _stats.SetModifier(UnitStatKind.Defense, Flat(new StatModifierSource(), 0.4f));
            _stats.SetModifier(UnitStatKind.Defense, Flat(new StatModifierSource(), 0.6f));

            // (50 + 20) × 1.25 = 87.5는 짝수 88로 맞춘다. 방어력은 95%를 넘지 않는다.
            Assert.That(Read(UnitStatKind.Attack), Is.EqualTo(88f));
            Assert.That(Read(UnitStatKind.Defense), Is.EqualTo(0.95f));
        }

        [Test]
        public void TakeDamageAndHeal_BeyondLimits_StopsAtZeroAndMax()
        {
            _stats.TakeDamage(1000f);
            Assert.That(_stats.Health, Is.Zero);

            _stats.Heal(30f);
            Assert.That(_stats.Health, Is.EqualTo(30f));

            _stats.Heal(1000f);
            Assert.That(_stats.Health, Is.EqualTo(100f));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void TakeDamageAndHeal_InvalidAmount_ThrowsWithoutChange(float amount)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _stats.TakeDamage(amount));
            Assert.Throws<ArgumentOutOfRangeException>(() => _stats.Heal(amount));
            Assert.That(_stats.Health, Is.EqualTo(100f));
        }

        private float Read(UnitStatKind kind)
        {
            return _stats.Get(kind).CurrentValue;
        }

        private static StatModifier Flat(StatModifierSource source, float value)
        {
            return new StatModifier(source, StatModifierType.Flat, value);
        }

        private static StatModifier Percent(StatModifierSource source, float value)
        {
            return new StatModifier(source, StatModifierType.Percent, value);
        }

        private static UnitStatTable CreateTable()
        {
            return new UnitStatTable(new Dictionary<UnitStatKind, StarValues>
            {
                [UnitStatKind.MaxHealth] = new StarValues(new[] { 100f, 200f, 400f }, 50f),
                [UnitStatKind.Attack] = new StarValues(new[] { 50f }, 0f),
            });
        }
    }
}
