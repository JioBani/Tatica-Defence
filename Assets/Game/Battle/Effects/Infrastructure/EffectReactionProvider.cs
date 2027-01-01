using System;
using Common.Scripts.StatusEffect;
using Common.Scripts.StatusEffect.HookProvider;
using Tatica.Battle.Effects.Application;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Infrastructure.Contracts;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>유닛에 걸린 효과 중 한 종류의 사건에 반응하는 것을 모아 두고, 일어난 사건을 반응 대기열에 넘긴다.</summary>
    public abstract class EffectReactionProvider<TEvent> : StatusEffectHookProvider<IEffectReaction<TEvent>>
    {
        private readonly Func<EffectReactionQueue> _getReactions;

        protected EffectReactionProvider(Func<EffectReactionQueue> getReactions)
        {
            _getReactions = getReactions;
        }

        /// <summary>SE가 담고 있는 순수 효과의 반응을 쓴다. 담은 효과가 없는 SE는 직접 구현한 반응을 쓴다.</summary>
        protected override IEffectReaction<TEvent> FindHook(StatusEffect statusEffect)
        {
            return statusEffect is IEffectReactionSource source ? source.FindReaction<TEvent>() : base.FindHook(statusEffect);
        }

        protected void Publish(TEvent battleEvent)
        {
            // 반응할 효과가 없는 유닛은 대기열을 전달받지 않았어도 사건을 일으킬 수 있다.
            if (StatusEffects.Count > 0)
            {
                _getReactions().Publish<TEvent>(StatusEffects, battleEvent);
            }
        }
    }
}
