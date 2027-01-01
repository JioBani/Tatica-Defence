using Common.Scripts.StatusEffect.HookProvider;
using Tatica.Battle.Effects.Application.Contracts;

namespace Tatica.Battle.Effects.Infrastructure.Contracts
{
    /// <summary>유닛에 걸린 SE 가운데 사건에 반응하는 효과를 담은 것. 훅 연결은 여기서 꺼낸 효과에 사건을 알린다.</summary>
    public interface IEffectReactionSource : IStatusEffectHook
    {
        /// <summary>이 사건에 반응하지 않는 효과면 null이다. 걸려 있는 동안 같은 객체를 돌려준다.</summary>
        IEffectReaction<TEvent> FindReaction<TEvent>();
    }
}
