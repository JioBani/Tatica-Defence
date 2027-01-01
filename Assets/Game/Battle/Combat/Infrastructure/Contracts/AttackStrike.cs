using System;
using Tatica.Battle.Combat.Application;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Units.Application.Contracts;

namespace Tatica.Battle.Combat.Infrastructure.Contracts
{
    /// <summary>
    /// 투사체 한 발의 피해 처리. 공격자가 전장에 있으면 적중 시점의 능력치를 읽고,
    /// 풀로 돌아갔으면 발사할 때 저장한 공격 측 수치를 쓴다. 대상의 방어와 치명타 난수는 항상 적중 시점에 정한다.
    /// </summary>
    public sealed class AttackStrike : IShotExecution
    {
        private readonly AttackSource _attacker;
        private readonly Victim _victim;
        private readonly Func<IUnitStats, float> _readBaseDamage;
        private readonly DamageInput _launchInput;

        public AttackStrike(AttackSource attacker, Victim victim, Func<IUnitStats, float> readBaseDamage)
        {
            _attacker = attacker;
            _victim = victim;
            _readBaseDamage = readBaseDamage;
            _launchInput = ReadCurrentInput();
        }

        public void Hit(bool isAttackerPresent)
        {
            DamageInput input = isAttackerPresent
                ? ReadCurrentInput()
                : _launchInput.WithDefense(_victim.Unit.Stats.Defense.CurrentValue);
            float damage = CombatResolver.ResolveDamage(input, UnityEngine.Random.value);

            // 재사용된 객체는 다른 유닛이므로 이전 발사의 적중을 알리지 않는다.
            _victim.Hit(new AttackContext(damage, isAttackerPresent ? _attacker : null, _victim));
        }

        /// <summary>맞지 않은 공격은 피해도 통지도 남기지 않는다.</summary>
        public void Cancel()
        {
        }

        private DamageInput ReadCurrentInput()
        {
            IUnitStats stats = _attacker.Unit.Stats;
            return DamageInputReader.Read(stats, _victim.Unit.Stats, _readBaseDamage(stats));
        }
    }
}
