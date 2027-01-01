using Tatica.Battle.Effects.Domain.Contracts;

namespace Tatica.Battle.Effects.Application.Contracts
{
    /// <summary>한 종류의 사건에 반응하는 효과.</summary>
    /// <typeparam name="TEvent">이미 확정된 사건의 값.</typeparam>
    public interface IEffectReaction<TEvent>
    {
        EffectKey Key { get; }

        /// <summary>작을수록 먼저 처리한다. 같으면 키 순서다. 순서에 따라 결과가 달라져야 하는 효과만 기본값 0을 바꾼다.</summary>
        int Priority { get; }

        /// <summary>
        /// 사건이 일어난 시점의 상태로 판정하고 필요한 행동을 요청한다. 같은 사건의 다른 효과도 같은 상태로 판정하도록
        /// 여기서는 횟수처럼 효과 안에만 있는 값만 바꾸고, 유닛을 바꾸는 일은 행동으로 요청한다.
        /// </summary>
        void React(TEvent battleEvent, IEffectRequests requests);
    }
}
