using Common.Scripts.StatusEffect.HookProvider;
using Scenes.Battle.Feature.Units.Attackables;
using Scenes.Battle.Feature.Units.Attackers;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>
    /// Attacker의 공격 적중 이벤트를 IOnAttackHitHook SE들에게 전달하는 Provider.
    /// </summary>
    public class OnAttackHitHookProvider : StatusEffectHookProvider<IOnAttackHitHook>
    {
        private readonly Attacker _attacker;

        public OnAttackHitHookProvider(Attacker attacker)
        {
            _attacker = attacker;
            _attacker.OnAttackHitEvent += HandleAttackHit;
        }

        /// <summary>공격 적중 시 캐싱된 SE들에게 훅을 전달한다.</summary>
        private void HandleAttackHit(AttackContext context)
        {
            foreach (var hook in StatusEffects)
            {
                hook.OnAttackHit(context);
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
