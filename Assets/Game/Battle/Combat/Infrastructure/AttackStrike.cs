using System;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Units.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Combat.Infrastructure
{
    /// <summary>
    /// 투사체 한 발의 피해 처리. 공격자가 전장에 있으면 적중 시점의 능력치를 읽고,
    /// 풀로 돌아갔으면 발사할 때 저장한 공격 측 수치를 쓴다. 대상의 방어와 치명타 난수는 항상 적중 시점에 정한다.
    /// </summary>
    public sealed class AttackStrike : IShotExecution
    {
        private readonly AttackSource _attacker;
        private readonly AttackTarget _victim;
        private readonly ShotRequest _request;
        private readonly Action _onEnded;
        private readonly ICombatResolver _combat;
        private readonly UnitSpawnId _attackerId;
        private readonly DamageInput _launchInput;

        /// <param name="onEnded">적중이나 취소 처리가 끝나면 불린다. 처리 중 예외가 나도 불린다. 알릴 곳이 없으면 null이다.</param>
        public AttackStrike(
            AttackSource attacker, AttackTarget victim, ShotRequest request, Action onEnded, ICombatResolver combat)
        {
            _combat = combat;
            _attacker = attacker;
            _victim = victim;
            _request = request;
            _onEnded = onEnded;
            _attackerId = attacker.Unit.SpawnId;
            _launchInput = ReadCurrentInput();
        }

        public void Hit(bool isAttackerPresent)
        {
            try
            {
                DamageInput input = isAttackerPresent
                    ? ReadCurrentInput()
                    : _launchInput.WithDefense(_victim.Unit.Stats.Defense.CurrentValue);
                float damage = _combat.ResolveDamage(input, UnityEngine.Random.value);

                // 재사용된 객체는 다른 유닛이므로 이전 발사의 적중을 알리지 않는다.
                var hit = new AttackHit(_attackerId, _victim.Unit.SpawnId, damage, _request.Cause);
                _victim.Hit(new AttackContext(hit, isAttackerPresent ? _attacker : null, _victim));
            }
            finally
            {
                _onEnded?.Invoke();
            }
        }

        /// <summary>맞지 않은 공격은 피해 없이 끝만 알린다.</summary>
        public void Cancel()
        {
            _onEnded?.Invoke();
        }

        private DamageInput ReadCurrentInput()
        {
            IUnitStats stats = _attacker.Unit.Stats;
            return DamageInputReader.Read(stats, _victim.Unit.Stats, _request.ReadBaseDamage(stats));
        }
    }
}
