using System;
using Tatica.Battle.Effects.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Combat.Domain.Contracts
{
    /// <summary>공격 한 번의 적중. 피해, 원인과 관련 유닛이 모두 정해진 값이다.</summary>
    public readonly struct AttackHit
    {
        /// <param name="attacker">발사하거나 효과를 일으킨 당시의 공격자.</param>
        /// <param name="source">추가 피해를 준 효과. 기본 공격과 스킬이면 null이다.</param>
        public AttackHit(
            UnitSpawnId attacker, UnitSpawnId target, float damage, AttackCause cause, EffectKey? source = null)
        {
            if (!Enum.IsDefined(typeof(AttackCause), cause))
            {
                throw new ArgumentOutOfRangeException(nameof(cause), cause, "공격의 원인을 정해야 한다.");
            }
            if ((cause == AttackCause.ExtraDamage) != source.HasValue)
            {
                throw new ArgumentException($"추가 피해만 출처 효과를 가진다. 원인 {cause}, 출처 {source}", nameof(source));
            }

            Attacker = attacker;
            Target = target;
            Damage = damage;
            Cause = cause;
            Source = source;
        }

        public UnitSpawnId Attacker { get; }

        public UnitSpawnId Target { get; }

        public float Damage { get; }

        public AttackCause Cause { get; }

        public EffectKey? Source { get; }
    }
}
