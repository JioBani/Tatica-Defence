namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>다른 기능이 쓸 수 있는 라운드 조회와 플레이어 요청. 현재 단계에 맞지 않는 요청은 상태를 바꾸지 않는다.</summary>
    public interface IRoundFlow
    {
        int RoundIndex { get; }

        /// <summary>엑스트라의 0부터 시작하는 순번. 정규 구간이면 -1이다.</summary>
        int ExtraOrdinal { get; }

        int RemainingFailureCount { get; }

        IRoundValue<int> FailureCount { get; }

        IRoundValue<bool> IsExtraActive { get; }

        void RequestReady();

        /// <summary>엑스트라 진행 중이면 승리로 전장을 끝낸다. 그 밖에는 false를 반환한다.</summary>
        bool TryExitWithVictory();
    }
}
