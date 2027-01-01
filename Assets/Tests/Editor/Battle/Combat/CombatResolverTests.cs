using NUnit.Framework;
using Scenes.Battle.Feature.Units.UnitStats.UnitStatSheets;
using Tatica.Battle.Combat.Application;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Combat.Infrastructure;

namespace Tatica.Tests.Editor.Battle.Combat
{
    /// <summary>능력치 시트에서 읽은 값이 치명타 판정과 피해 계산에 바르게 전달되는지 검사한다.</summary>
    public class CombatResolverTests
    {
        private UnitStatSheet _attacker;
        private UnitStatSheet _victim;

        [SetUp]
        public void SetUp()
        {
            // 두 시트에 서로 다른 값을 넣어 공격자와 피격자가 바뀌면 결과가 달라지게 한다.
            _attacker = CreateSheet(
                attack: 100f, criticalChance: 0.25f, criticalMultiplier: 1.5f, defense: 0.5f, increase: 0.2f);
            _victim = CreateSheet(
                attack: 30f, criticalChance: 1f, criticalMultiplier: 3f, defense: 0.3f, increase: 0.9f);
        }

        [TestCase(0f, 126f)]
        [TestCase(0.24f, 126f)]
        [TestCase(0.25f, 84f)]
        [TestCase(1f, 84f)]
        public void ResolveDamage_Attack_IsCriticalOnlyBelowChance(float roll, float expected)
        {
            DamageInput input = DamageInputReader.ReadAttack(_attacker, _victim);

            Assert.That(CombatResolver.ResolveDamage(input, roll), Is.EqualTo(expected));
        }

        [Test]
        public void ResolveDamage_ZeroChance_NeverCritical()
        {
            _attacker.CriticalChance.SetBaseValue(0f);

            float damage = CombatResolver.ResolveDamage(DamageInputReader.ReadAttack(_attacker, _victim), 0f);

            Assert.That(damage, Is.EqualTo(84f));
        }

        [Test]
        public void ResolveDamage_AttackWithCoefficient_MultipliesAttackPower()
        {
            DamageInput input = DamageInputReader.ReadAttack(_attacker, _victim, coefficient: 2f);

            Assert.That(CombatResolver.ResolveDamage(input, 0f), Is.EqualTo(252f));
        }

        [Test]
        public void ResolveDamage_Skill_UsesSkillBaseDamageInsteadOfAttackPower()
        {
            DamageInput input = DamageInputReader.ReadSkill(_attacker, _victim, baseDamage: 200f);

            Assert.That(CombatResolver.ResolveDamage(input, 0f), Is.EqualTo(252f));
            Assert.That(CombatResolver.ResolveDamage(input, 1f), Is.EqualTo(168f));
        }

        private static UnitStatSheet CreateSheet(
            float attack, float criticalChance, float criticalMultiplier, float defense, float increase)
        {
            var sheet = new UnitStatSheet();
            sheet.Attack.SetBaseValue(attack);
            sheet.CriticalChance.SetBaseValue(criticalChance);
            sheet.CriticalDamageMultiplier.SetBaseValue(criticalMultiplier);
            sheet.Defense.SetBaseValue(defense);
            sheet.DamageDealtIncrease.SetBaseValue(increase);
            return sheet;
        }
    }
}
