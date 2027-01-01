using Scenes.Battle.Feature.Units.UnitStats.UnitStatSheets;
using Tatica.Battle.Combat.Domain.Contracts;

namespace Tatica.Battle.Combat.Infrastructure
{
    /// <summary>공격자와 피격자의 현재 능력치에서 피해 계산 입력을 읽는다.</summary>
    public static class DamageInputReader
    {
        /// <summary>공격력에 계수를 곱하는 공격의 입력을 읽는다.</summary>
        public static DamageInput ReadAttack(UnitStatSheet attacker, UnitStatSheet victim, float coefficient = 1f)
        {
            return Read(attacker, victim, attacker.Attack.CurrentValue, coefficient);
        }

        /// <summary>스킬이 직접 계산한 기초 피해의 입력을 읽는다.</summary>
        public static DamageInput ReadSkill(UnitStatSheet attacker, UnitStatSheet victim, float baseDamage)
        {
            return Read(attacker, victim, baseDamage, 1f);
        }

        private static DamageInput Read(
            UnitStatSheet attacker, UnitStatSheet victim, float baseDamage, float coefficient)
        {
            return new DamageInput(
                baseDamage,
                coefficient,
                attacker.CriticalChance.CurrentValue,
                attacker.CriticalDamageMultiplier.CurrentValue,
                victim.Defense.CurrentValue,
                attacker.DamageDealtIncrease.CurrentValue);
        }
    }
}
