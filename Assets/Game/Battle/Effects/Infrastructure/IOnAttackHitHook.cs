using Common.Scripts.StatusEffect.HookProvider;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Effects.Application.Contracts;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>효과를 가진 유닛의 공격이 적중한 사건에 반응하는 SE 훅 인터페이스.</summary>
    public interface IOnAttackHitHook : IStatusEffectHook, IEffectReaction<AttackContext>
    {
    }
}
