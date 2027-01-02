using Tatica.Battle.Effects.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using UnityEngine;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>유닛의 행동 상태 변화를 그 유닛에 걸린 효과에 연결한다. 미리보기 침략자처럼 상태 관리자가 없는 프리팹은 연결하지 않는다.</summary>
    public class ActionStateHookBinder : EffectHookBinder
    {
        [SerializeField] private StatusEffectController statusEffectController;
        [SerializeField] private ActionStateController actionStateController;

        private void Awake()
        {
            if (statusEffectController != null && actionStateController != null)
            {
                statusEffectController.AddHookProvider(
                    new OnActionStateChangedHookProvider(actionStateController, GetReactions));
            }
        }
    }
}
