using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Combat.Application.Contracts
{
    /// <summary>발사한 투사체 한 발의 비행.</summary>
    public interface IProjectileFlight
    {
        /// <summary>같은 전투에서 같은 대상을 아직 노릴 수 있는지 확인한다. 공격자가 사라져도 이미 쏜 투사체는 날아간다.</summary>
        bool CanContinue(UnitSpawnId currentTarget, BattleAttempt currentBattle);

        /// <summary>발사한 유닛이 아직 전장에 있는지 확인한다. 다운된 채 남아 있으면 있는 것으로 본다.</summary>
        bool IsAttackerPresent(UnitSpawnId currentAttacker);

        /// <summary>한 프레임을 진행한다. 적중과 수명 만료가 겹치면 적중이 우선한다.</summary>
        FlightState Advance(float sqrDistance, float deltaTime);
    }
}
