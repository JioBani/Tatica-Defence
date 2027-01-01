using Common.Scripts.StatusEffect;
using Scenes.Battle.Feature.Units.ActionStates;
using UnityEngine;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>
    /// OnActionStateChangedHookProvider를 StatusEffectController에 등록하는 바인더 컴포넌트.
    /// 프리팹의 HookProviders 오브젝트에 부착한다.
    /// </summary>
    public class ActionStateHookBinder : MonoBehaviour
    {
        [SerializeField] private StatusEffectController statusEffectController;
        [SerializeField] private ActionStateController actionStateController;

        private void Awake()
        {
            if (statusEffectController != null && actionStateController != null)
            {
                statusEffectController.AddHookProvider(
                    new OnActionStateChangedHookProvider(actionStateController));
            }
        }
    }
}
