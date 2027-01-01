using System.Collections.Generic;
using Tatica.Battle.Combat.Domain;
using Tatica.Battle.Combat.Domain.Contracts;

namespace Tatica.Battle.Combat.Application
{
    /// <summary>전장에서 읽은 값으로 공격 대상과 피해를 확정한다. 상태를 갖지 않는다.</summary>
    public static class CombatResolver
    {
        /// <summary>적중 한 번의 치명타 여부를 정하고 피해를 계산한다.</summary>
        /// <param name="criticalRoll">적중할 때마다 새로 뽑은 0 이상 1 이하의 난수.</param>
        public static float ResolveDamage(DamageInput input, float criticalRoll)
        {
            bool isCritical = criticalRoll < input.CriticalChance;
            return DamageCalculator.Calculate(input, isCritical);
        }

        /// <summary>가장 가까운 후보의 위치 번호를 반환한다. 거리가 같으면 앞선 후보를 고르고, 후보가 없으면 -1을 반환한다.</summary>
        public static int FindNearestTarget(CombatPosition origin, IReadOnlyList<CombatPosition> candidates)
        {
            return NearestTargetRule.FindIndex(origin, candidates);
        }
    }
}
