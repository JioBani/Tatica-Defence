using System;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Combat.Application
{
    /// <summary>
    /// 발사한 투사체 한 발의 비행. 발사 당시의 공격자, 대상과 전투를 기억해 재사용된 유닛을 다른 유닛으로 구분한다.
    /// </summary>
    public sealed class ProjectileFlight
    {
        private readonly UnitSpawnId _attacker;
        private readonly UnitSpawnId _target;
        private readonly BattleAttempt _battle;
        private readonly float _hitRadius;
        private readonly float _maxLifetime;

        private float _life;

        public ProjectileFlight(
            UnitSpawnId attacker, UnitSpawnId target, BattleAttempt battle, float hitRadius, float maxLifetime)
        {
            if (!attacker.IsValid || !target.IsValid || !battle.IsActive)
            {
                throw new ArgumentException($"전장에 있는 유닛끼리 전투 중에만 발사할 수 있다. 공격자 {attacker}, 대상 {target}, {battle}");
            }
            _attacker = attacker;
            _target = target;
            _battle = battle;
            _hitRadius = hitRadius;
            _maxLifetime = maxLifetime;
        }

        /// <summary>같은 전투에서 같은 대상을 아직 노릴 수 있는지 확인한다. 공격자가 사라져도 이미 쏜 투사체는 날아간다.</summary>
        public bool CanContinue(UnitSpawnId currentTarget, BattleAttempt currentBattle)
        {
            return _target.Equals(currentTarget) && _battle.Equals(currentBattle);
        }

        /// <summary>발사한 유닛이 아직 전장에 있는지 확인한다. 다운된 채 남아 있으면 있는 것으로 본다.</summary>
        public bool IsAttackerPresent(UnitSpawnId currentAttacker)
        {
            return _attacker.Equals(currentAttacker);
        }

        /// <summary>한 프레임을 진행한다. 적중과 수명 만료가 겹치면 적중이 우선한다.</summary>
        public FlightState Advance(float sqrDistance, float deltaTime)
        {
            _life += deltaTime;

            FlightState state = FlightState.Flying;
            if (sqrDistance <= _hitRadius * _hitRadius)
            {
                state = FlightState.Hit;
            }
            else if (_life > _maxLifetime)
            {
                state = FlightState.Expired;
            }
            return state;
        }
    }
}
