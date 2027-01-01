using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>
    /// 라운드를 진행시키는 시스템 입력. 전투 결과와 대기 완료를 아는 연결부만 보유하고, 다른 기능에는 IRoundFlow만 제공한다.
    /// 현재 단계에 맞지 않는 입력은 상태를 바꾸지 않는다.
    /// </summary>
    public interface IRoundDriver : IRoundFlow
    {
        /// <summary>누적 패배와 엑스트라 표시를 초기화한다. 회차와 예약된 재도전은 유지한다.</summary>
        void ResetRecords();

        /// <summary>첫 회차를 확정한 뒤 정비를 시작한다.</summary>
        void Start();

        /// <summary>전투 준비 대기가 끝났을 때 호출한다.</summary>
        void CompleteReady();

        void WinCombat();

        void LoseCombat();

        /// <summary>승리 후 대기가 끝났을 때 호출한다.</summary>
        void CompleteVictory();

        /// <summary>패배 후 대기가 끝났을 때 호출한다. 패배가 기록되지 않았으면 InvalidOperationException이 발생한다.</summary>
        void CompleteDefeat();

        /// <summary>연결부가 단계 진입을 알리는 순서 안에서 호출한다. 패배 기록과 전장 종료 통지를 처리한다.</summary>
        void HandlePhaseEntered(RoundPhase phase);
    }
}
