using System;
using Common.Scripts.StateBase;
using Common.Scripts.StatusEffect.HookProvider;
using Scenes.Battle.Feature.Units.ActionStates;
using Tatica.Battle.Effects.Application;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>ActionStateController의 상태 진입과 이탈을 IOnActionStateChangedHook SE들의 반응 대기열로 넘기는 Provider.</summary>
    public class OnActionStateChangedHookProvider
        : StatusEffectHookProvider<IOnActionStateChangedHook>, IStateListener<UnitActionState>
    {
        private readonly ActionStateController _actionStateController;
        private readonly Func<EffectReactionQueue> _getReactions;

        public OnActionStateChangedHookProvider(
            ActionStateController actionStateController, Func<EffectReactionQueue> getReactions)
        {
            _actionStateController = actionStateController;
            _getReactions = getReactions;
            _actionStateController.RegisterListener(this);
        }

        void IStateListener<UnitActionState>.OnStateEnter(UnitActionState stateType)
        {
            Publish(stateType, isEntered: true);
        }

        void IStateListener<UnitActionState>.OnStateExit(UnitActionState stateType)
        {
            Publish(stateType, isEntered: false);
        }

        void IStateListener<UnitActionState>.OnStateRun(UnitActionState stateType)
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

        private void Publish(UnitActionState state, bool isEntered)
        {
            if (StatusEffects.Count > 0)
            {
                _getReactions().Publish<UnitStateChange>(
                    StatusEffects, new UnitStateChange(_actionStateController.UnitId, state, isEntered));
            }
        }
    }
}
