using Common.Scripts.StatusEffect.HookProvider;
using Tatica.Battle.Combat.Infrastructure.Contracts;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>
    /// 공격 적중 시 호출되는 SE 훅 인터페이스.
    /// </summary>
    public interface IOnAttackHitHook : IStatusEffectHook
    {
        /// <summary>공격이 적중했을 때 호출된다.</summary>
        /// <param name="context">공격 컨텍스트. Source가 null이면 일반 공격.</param>
        void OnAttackHit(AttackContext context);
    }
}
