using Common.Scripts.StatusEffect.HookProvider;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>효과를 가진 유닛의 행동 상태가 바뀐 사건에 반응하는 SE 훅 인터페이스.</summary>
    public interface IOnActionStateChangedHook : IStatusEffectHook, IEffectReaction<UnitStateChange>
    {
    }
}
