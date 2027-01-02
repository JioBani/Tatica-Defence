using System.Collections.Generic;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Combat.Application.Contracts
{
    /// <summary>전장에서 읽은 값으로 공격 대상, 피해와 투사체의 비행을 정한다.</summary>
    public interface ICombatResolver
    {
        /// <summary>적중 한 번의 치명타 여부를 정하고 피해를 계산한다.</summary>
        /// <param name="criticalRoll">적중할 때마다 새로 뽑은 0 이상 1 이하의 난수.</param>
        float ResolveDamage(DamageInput input, float criticalRoll);

        /// <summary>가장 가까운 후보의 위치 번호를 반환한다. 거리가 같으면 앞선 후보를 고르고, 후보가 없으면 -1을 반환한다.</summary>
        int FindNearestTarget(CombatPosition origin, IReadOnlyList<CombatPosition> candidates);

        /// <summary>투사체 한 발의 비행을 시작한다. 전투 중이 아니거나 유닛이 전장에 없으면 예외가 난다.</summary>
        IProjectileFlight StartFlight(
            UnitSpawnId attacker, UnitSpawnId target, BattleAttempt battle, float hitRadius, float maxLifetime);
    }
}
