using NUnit.Framework;
using Tatica.Battle.Combat.Application;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Combat.Infrastructure;
using Tatica.Battle.Units.Application;
using Tatica.Content.Units;
using Tatica.Tests.Editor.Battle.Units;

namespace Tatica.Tests.Editor.Battle.Combat
{
    /// <summary>능력치 시트에서 읽은 값이 치명타 판정과 피해 계산에 바르게 전달되는지 검사한다.</summary>
    public class CombatResolverTests
    {
        private readonly CombatResolver _combat = new CombatResolver();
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
            DamageInput input = ReadAttack();

            Assert.That(_combat.ResolveDamage(input, roll), Is.EqualTo(expected));
        }

        [Test]
        public void ResolveDamage_ZeroChance_NeverCritical()
        {
            _attacker = CreateSheet(
                attack: 100f, criticalChance: 0f, criticalMultiplier: 1.5f, defense: 0.5f, increase: 0.2f);

            float damage = _combat.ResolveDamage(ReadAttack(), 0f);

            Assert.That(damage, Is.EqualTo(84f));
        }

        [Test]
        public void ResolveDamage_Skill_UsesSkillBaseDamageInsteadOfAttackPower()
        {
            DamageInput input = DamageInputReader.Read(_attacker, _victim, baseDamage: 200f);

            Assert.That(_combat.ResolveDamage(input, 0f), Is.EqualTo(252f));
            Assert.That(_combat.ResolveDamage(input, 1f), Is.EqualTo(168f));
        }

        private DamageInput ReadAttack()
        {
            return DamageInputReader.Read(_attacker, _victim, _attacker.Attack.CurrentValue);
        }

        private static UnitStatSheet CreateSheet(
            float attack, float criticalChance, float criticalMultiplier, float defense, float increase)
        {
            var sheet = new UnitStatSheet();
            sheet.Initialize(TestStatTables.Create(
                (UnitStatKind.Attack, attack),
                (UnitStatKind.CriticalChance, criticalChance),
                (UnitStatKind.CriticalDamageMultiplier, criticalMultiplier),
                (UnitStatKind.Defense, defense),
                (UnitStatKind.DamageDealtIncrease, increase)));
            return sheet;
        }
    }
}
