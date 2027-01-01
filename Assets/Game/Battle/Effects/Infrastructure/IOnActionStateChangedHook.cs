using Common.Scripts.StatusEffect.HookProvider;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Effects.Infrastructure
{
    /// <summary>
    /// 유닛 행동 상태 변경 시 호출되는 SE 훅 인터페이스.
    /// </summary>
    public interface IOnActionStateChangedHook : IStatusEffectHook
    {
        /// <summary>행동 상태에 진입했을 때 호출된다.</summary>
        void OnActionStateEnter(UnitActionState stateType);

        /// <summary>행동 상태에서 나갈 때 호출된다.</summary>
        void OnActionStateExit(UnitActionState stateType);
    }
}
