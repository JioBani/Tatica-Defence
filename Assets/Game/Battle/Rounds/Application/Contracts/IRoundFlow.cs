namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>
    /// 플레이어가 라운드에 하는 요청. 요청하는 곳만 받고, 읽기만 하면 IRoundStatus를 받는다.
    /// 현재 단계에 맞지 않는 요청은 상태를 바꾸지 않는다. 전환 통지 중에 들어온 요청은 통지가 끝난 뒤 순서대로 다시 확인하고 실행한다.
    /// </summary>
    public interface IRoundFlow : IRoundStatus
    {
        void RequestReady();

        /// <summary>엑스트라 진행 중이면 승리 종료를 접수하고 true를 반환한다. 그 밖에는 false를 반환한다.</summary>
        bool TryExitWithVictory();
    }
}
