using System;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Effects.Application.Contracts;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>AttackSource의 공격 적중을 그 유닛에 걸린 효과에 알린다. 씬 객체는 넘기지 않고 적중 값만 전달한다.</summary>
    public class OnAttackHitHookProvider : EffectReactionProvider<AttackHit>
    {
        private readonly AttackSource _attacker;

        public OnAttackHitHookProvider(AttackSource attacker, Func<IEffectReactionQueue> getReactions) : base(getReactions)
        {
            _attacker = attacker;
            _attacker.OnAttackHitEvent += HandleAttackHit;
        }

        public override void Dispose()
        {
            if (_attacker != null)
            {
                _attacker.OnAttackHitEvent -= HandleAttackHit;
            }
        }

        private void HandleAttackHit(AttackContext context)
        {
            Publish(context.Hit);
        }
    }
}
