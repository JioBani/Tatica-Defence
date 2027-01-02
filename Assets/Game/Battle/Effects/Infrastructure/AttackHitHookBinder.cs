using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Effects.Infrastructure.Contracts;
using UnityEngine;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>유닛의 공격 적중을 그 유닛에 걸린 효과에 연결한다. 미리보기 침략자처럼 공격기가 없는 프리팹은 연결하지 않는다.</summary>
    public class AttackHitHookBinder : EffectHookBinder
    {
        [SerializeField] private StatusEffectController statusEffectController;
        [SerializeField] private AttackSource attacker;

        private void Awake()
        {
            if (statusEffectController != null && attacker != null)
            {
                statusEffectController.AddHookProvider(new OnAttackHitHookProvider(attacker, GetReactions));
            }
        }
    }
}
