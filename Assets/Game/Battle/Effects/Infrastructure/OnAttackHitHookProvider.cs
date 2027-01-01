using System;
using Common.Scripts.StatusEffect.HookProvider;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Effects.Application;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>AttackSource의 공격 적중 이벤트를 IOnAttackHitHook SE들의 반응 대기열로 넘기는 Provider.</summary>
    public class OnAttackHitHookProvider : StatusEffectHookProvider<IOnAttackHitHook>
    {
        private readonly AttackSource _attacker;
        private readonly Func<EffectReactionQueue> _getReactions;

        public OnAttackHitHookProvider(AttackSource attacker, Func<EffectReactionQueue> getReactions)
        {
            _attacker = attacker;
            _getReactions = getReactions;
            _attacker.OnAttackHitEvent += HandleAttackHit;
        }

        private void HandleAttackHit(AttackContext context)
        {
            if (StatusEffects.Count > 0)
            {
                _getReactions().Publish<AttackContext>(StatusEffects, context);
            }
        }

        public override void Dispose()
        {
            if (_attacker != null)
            {
                _attacker.OnAttackHitEvent -= HandleAttackHit;
            }
        }
    }
}
