using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>라운드 진행을 읽고 변화를 듣는 창구. 표시하거나 조건으로만 쓰는 곳은 이 계약을 받는다.</summary>
    public interface IRoundStatus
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
    }
}
