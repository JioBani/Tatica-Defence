namespace Tatica.Battle.Rounds.Domain.Contracts
{
    /// <summary>전장의 진행 단계. 씬에 숫자로 저장되므로 기존 값을 바꾸지 않는다.</summary>
    public enum RoundPhase
    {
        /// <summary>정비</summary>
        Maintenance = 0,

        /// <summary>전투 준비</summary>
        Ready = 1,

        /// <summary>전투</summary>
        Combat = 2,

        /// <summary>전투 종료</summary>
        End = 3,

        /// <summary>라운드 실패</summary>
        RoundLose = 4,

        /// <summary>전장 승리</summary>
        BattleWin = 5,

        /// <summary>전장 패배</summary>
        BattleLose = 6,
    }
}
