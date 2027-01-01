namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>
    /// 라운드를 진행시키는 시스템 입력. 전투 결과와 대기 완료를 아는 연결부만 보유하고, 다른 기능에는 IRoundFlow만 제공한다.
    /// </summary>
    public interface IRoundDriver : IRoundFlow
    {
        bool HasStarted { get; }

        /// <summary>정규 회차가 쓰는 라운드 목록의 위치. 시작 전이거나 엑스트라이면 -1이다.</summary>
        int DefinitionIndex { get; }

        /// <summary>1회차 정비를 시작한다. 이미 시작했으면 false를 반환한다.</summary>
        bool TryStart(int normalRoundCount, bool isExtraEnabled);

        /// <summary>전투 준비 대기가 끝났을 때 호출한다.</summary>
        void CompleteReady();

        void WinCombat();

        void LoseCombat();

        /// <summary>승리 후 대기가 끝났을 때 호출한다.</summary>
        void CompleteVictory();

        /// <summary>패배 후 대기가 끝났을 때 호출한다.</summary>
        void CompleteDefeat();
    }
}
