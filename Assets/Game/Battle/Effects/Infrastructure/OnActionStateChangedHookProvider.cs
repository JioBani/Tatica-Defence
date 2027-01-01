using System;
using Common.Scripts.StateBase;
using Scenes.Battle.Feature.Units.ActionStates;
using Tatica.Battle.Effects.Application;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>ActionStateController의 상태 진입과 이탈을 그 유닛에 걸린 효과에 알린다.</summary>
    public class OnActionStateChangedHookProvider : EffectReactionProvider<UnitStateChange>, IStateListener<UnitActionState>
    {
        private readonly ActionStateController _actionStateController;

        public OnActionStateChangedHookProvider(
            ActionStateController actionStateController, Func<EffectReactionQueue> getReactions) : base(getReactions)
        {
            _actionStateController = actionStateController;
            _actionStateController.RegisterListener(this);
        }

        void IStateListener<UnitActionState>.OnStateEnter(UnitActionState stateType)
        {
            Publish(new UnitStateChange(_actionStateController.UnitId, stateType, isEntered: true));
        }

        void IStateListener<UnitActionState>.OnStateExit(UnitActionState stateType)
        {
            Publish(new UnitStateChange(_actionStateController.UnitId, stateType, isEntered: false));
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
    }
}
