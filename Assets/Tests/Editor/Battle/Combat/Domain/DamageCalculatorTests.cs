using NUnit.Framework;
using Tatica.Battle.Combat.Domain;
using Tatica.Battle.Combat.Domain.Contracts;

namespace Tatica.Tests.Editor.Battle.Combat.Domain
{
    public class DamageCalculatorTests
    {
        [Test]
        public void Calculate_NoModifiers_ReturnsBaseDamage()
        {
            Assert.That(Calculate(), Is.EqualTo(100f));
        }

        [Test]
        public void Calculate_Coefficient_MultipliesBaseDamage()
        {
            Assert.That(Calculate(coefficient: 1.5f), Is.EqualTo(150f));
        }

        [Test]
        public void Calculate_Critical_AppliesCriticalMultiplierOnlyWhenCritical()
        {
            Assert.That(Calculate(isCritical: true), Is.EqualTo(150f));
            Assert.That(Calculate(isCritical: false), Is.EqualTo(100f));
        }

        [Test]
        public void Calculate_Defense_ReducesDamage()
        {
            Assert.That(Calculate(defense: 0.3f), Is.EqualTo(70f));
        }

        [Test]
        public void Calculate_DamageDealtIncrease_IncreasesDamage()
        {
            Assert.That(Calculate(damageDealtIncrease: 0.2f), Is.EqualTo(120f));
        }

        [TestCase(100f, 126f)]
        [TestCase(200f, 252f)]
        public void Calculate_AllFactors_AppliesEachOnce(float baseDamage, float expected)
        {
            // 기초 피해 × 1.5(치명타) × 0.7(방어) × 1.2(피해 증가)
            float damage = Calculate(baseDamage, defense: 0.3f, damageDealtIncrease: 0.2f, isCritical: true);

            Assert.That(damage, Is.EqualTo(expected));
        }

        [Test]
        public void Calculate_RoundedBoundary_KeepsWholeNumber()
        {
            // 0.33f의 오차로 66이 되지 않아야 한다. 중간값을 반올림하는 시점이 바뀌면 이 값이 달라진다.
            Assert.That(Calculate(defense: 0.33f), Is.EqualTo(67f));
        }

        [Test]
        public void Calculate_Fraction_TruncatesAfterAllFactors()
        {
            // 5 × 1.5 × 1.5 = 11.25. 치명타 뒤에 먼저 버리면 7 × 1.5 = 10.5에서 10이 된다.
            Assert.That(Calculate(5f, damageDealtIncrease: 0.5f, isCritical: true), Is.EqualTo(11f));
            Assert.That(Calculate(99.9f), Is.EqualTo(99f));
        }

        [TestCase(0f)]
        [TestCase(-10f)]
        public void Calculate_NoPositiveDamage_ReturnsZero(float baseDamage)
        {
            Assert.That(Calculate(baseDamage), Is.Zero);
        }

        private static float Calculate(
            float baseDamage = 100f,
            float coefficient = 1f,
            float defense = 0f,
            float damageDealtIncrease = 0f,
            bool isCritical = false)
        {
            var input = new DamageInput(
                baseDamage,
                coefficient,
                criticalChance: 0f,
                criticalDamageMultiplier: 1.5f,
                defense: defense,
                damageDealtIncrease: damageDealtIncrease);
            return DamageCalculator.Calculate(input, isCritical);
        }
    }
}
