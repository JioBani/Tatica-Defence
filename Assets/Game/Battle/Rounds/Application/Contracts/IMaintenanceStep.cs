namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>정비가 시작되고 끝날 때 한 기능이 할 일. 기능끼리의 순서는 RoundFlow가 정한다.</summary>
    public interface IMaintenanceStep
    {
        /// <param name="roundNumber">1부터 세는 회차. 재도전이면 같은 회차로 다시 부른다.</param>
        void BeginMaintenance(int roundNumber);

        void EndMaintenance();
    }
}
