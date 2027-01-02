using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Units.Application.Contracts;

namespace Tatica.Battle.Combat.Infrastructure
{
    /// <summary>공격자와 피격자의 현재 능력치에서 피해 계산 입력을 읽는다.</summary>
    public static class DamageInputReader
    {
        /// <summary>기초 피해는 일반 공격이나 스킬이 정해서 넘긴다.</summary>
        public static DamageInput Read(IUnitStats attacker, IUnitStats victim, float baseDamage)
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
