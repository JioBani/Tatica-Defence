using System.Collections.Generic;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Domain;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Combat.Application
{
    /// <summary>전장에서 읽은 값으로 공격 대상과 피해를 확정한다. 상태를 갖지 않는다.</summary>
    public sealed class CombatResolver : ICombatResolver
    {
        public float ResolveDamage(DamageInput input, float criticalRoll)
        {
            bool isCritical = criticalRoll < input.CriticalChance;
            return DamageCalculator.Calculate(input, isCritical);
        }

        public int FindNearestTarget(CombatPosition origin, IReadOnlyList<CombatPosition> candidates)
        {
            return NearestTargetRule.FindIndex(origin, candidates);
        }

        public IProjectileFlight StartFlight(
            UnitSpawnId attacker, UnitSpawnId target, BattleAttempt battle, float hitRadius, float maxLifetime)
        {
            return new ProjectileFlight(attacker, target, battle, hitRadius, maxLifetime);
        }
    }
}
