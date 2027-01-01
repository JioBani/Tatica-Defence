using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Units.Application.Contracts;

namespace Tatica.Battle.Combat.Infrastructure
{
    /// <summary>공격자와 피격자의 현재 능력치에서 피해 계산 입력을 읽는다.</summary>
    public static class DamageInputReader
    {
        /// <summary>공격력을 기초 피해로 쓰는 일반 공격의 입력을 읽는다.</summary>
        public static DamageInput ReadAttack(IUnitStats attacker, IUnitStats victim)
        {
            return ReadSkill(attacker, victim, attacker.Attack.CurrentValue);
        }

        /// <summary>스킬이 직접 계산한 기초 피해의 입력을 읽는다.</summary>
        public static DamageInput ReadSkill(IUnitStats attacker, IUnitStats victim, float baseDamage)
        {
            return new DamageInput(
                baseDamage,
                attacker.CriticalChance.CurrentValue,
                attacker.CriticalDamageMultiplier.CurrentValue,
                victim.Defense.CurrentValue,
                attacker.DamageDealtIncrease.CurrentValue);
        }
    }
}
