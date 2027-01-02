namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>전투가 시작되고 끝날 때 한 기능이 할 일. 기능끼리의 순서는 RoundFlow가 정한다.</summary>
    public interface ICombatStep
    {
        void BeginCombat();

        /// <summary>승리, 패배와 퇴장이 모두 이 경로를 지난다.</summary>
        void EndCombat();
    }
}
