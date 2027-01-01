using Common.Scripts.StateBase;
using Common.Scripts.StatusEffect.HookProvider;
using Scenes.Battle.Feature.Units.ActionStates;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>
    /// ActionStateController의 상태 변경을 IOnActionStateChangedHook SE들에게 전달하는 Provider.
    /// IStateListener를 구현하여 상태 Enter/Exit를 수신한다.
    /// </summary>
    public class OnActionStateChangedHookProvider
        : StatusEffectHookProvider<IOnActionStateChangedHook>, IStateListener<ActionStateType>
    {
        private readonly ActionStateController _actionStateController;

        public OnActionStateChangedHookProvider(ActionStateController actionStateController)
        {
            _actionStateController = actionStateController;
            _actionStateController.RegisterListener(this);
        }

        void IStateListener<ActionStateType>.OnStateEnter(ActionStateType stateType)
        {
            foreach (var hook in StatusEffects)
            {
                hook.OnActionStateEnter(stateType);
            }
        }

        void IStateListener<ActionStateType>.OnStateExit(ActionStateType stateType)
        {
            foreach (var hook in StatusEffects)
            {
                hook.OnActionStateExit(stateType);
            }
        }

        void IStateListener<ActionStateType>.OnStateRun(ActionStateType stateType)
        {
            // 매 프레임 전달은 성능을 고려해 하지 않는다.
        }

        public override void Dispose()
        {
            if (_actionStateController != null)
            {
                _actionStateController.UnregisterListener(this);
            }
        }
    }
}
