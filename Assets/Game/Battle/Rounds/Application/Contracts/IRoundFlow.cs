using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>
    /// 다른 기능이 쓸 수 있는 라운드 조회와 플레이어 요청. 현재 단계에 맞지 않는 요청은 상태를 바꾸지 않는다.
    /// 전환 통지 중에 들어온 요청은 통지가 끝난 뒤 순서대로 다시 확인하고 실행한다.
    /// </summary>
    public interface IRoundFlow
    {
        /// <summary>현재 단계. 시작 전에는 정비로 읽힌다.</summary>
        RoundPhase CurrentPhase { get; }

        /// <summary>1부터 세는 현재 회차. 시작 전에는 0이고, 엑스트라는 정규 마지막 회차에 이어서 센다.</summary>
        int RoundNumber { get; }

        /// <summary>현재 회차에서 1부터 세는 시도. 재도전할 때만 오르고 시작 전에는 0이다.</summary>
        int AttemptNumber { get; }

        /// <summary>진행 중인 전투. 전투 단계가 아니면 None이다.</summary>
        BattleAttempt CurrentBattle { get; }

        /// <summary>엑스트라의 0부터 시작하는 순번. 정규 구간이면 -1이다.</summary>
        int ExtraOrdinal { get; }

        int RemainingFailureCount { get; }

        IRoundValue<int> FailureCount { get; }

        IRoundValue<bool> IsExtraActive { get; }

        /// <summary>전장이 끝날 때 확정한 결과. 끝나기 전에는 null이고 확정된 뒤에는 바뀌지 않는다.</summary>
        BattleResult Result { get; }

        void RequestReady();

        /// <summary>엑스트라 진행 중이면 승리 종료를 접수하고 true를 반환한다. 그 밖에는 false를 반환한다.</summary>
        bool TryExitWithVictory();
    }
}
