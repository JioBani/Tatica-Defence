using Common.Scripts.StatusEffect;
using Scenes.Battle.Feature.Units.Attackers;
using UnityEngine;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>
    /// OnAttackHitHookProvider를 StatusEffectController에 등록하는 바인더 컴포넌트.
    /// 프리팹의 HookProviders 오브젝트에 부착한다.
    /// </summary>
    public class AttackHitHookBinder : MonoBehaviour
    {
        [SerializeField] private StatusEffectController statusEffectController;
        [SerializeField] private Attacker attacker;

        private void Awake()
        {
            if (statusEffectController != null && attacker != null)
            {
                statusEffectController.AddHookProvider(new OnAttackHitHookProvider(attacker));
            }
        }
    }
}
