using System.Collections.Generic;

namespace Tatica.Battle.Effects.Application.Contracts
{
    /// <summary>한 전장의 사건을 알리고 효과 반응을 순서대로 처리한다.</summary>
    public interface IEffectReactionQueue
    {
        /// <summary>
        /// 확정된 사건을 알린다. 가장 바깥의 호출은 이어지는 행동까지 모두 끝낸 뒤 돌아온다.
        /// 효과가 예외를 던지면 그대로 전달하고, 남은 요청은 다음 사건에 섞이지 않게 버린다.
        /// </summary>
        /// <param name="reactions">지금 걸려 있는 효과. 처리하는 동안 늘거나 줄어도 된다.</param>
        void Publish<TEvent>(IReadOnlyList<IEffectReaction<TEvent>> reactions, TEvent battleEvent);
    }
}
