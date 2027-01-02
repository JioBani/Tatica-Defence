using Tatica.Battle.Rounds.Application.Contracts;

namespace Tatica.Battle.Effects.Application.Contracts
{
    /// <summary>한 전장의 모든 유닛이 함께 쓸 효과 대기열을 만든다.</summary>
    public interface IEffectReactionQueueFactory
    {
        /// <param name="rounds">진행 중인 전투를 읽는 라운드. 전투가 바뀌면 이전 전투에서 요청한 행동을 버린다.</param>
        IEffectReactionQueue Create(IRoundFlow rounds);
    }
}
