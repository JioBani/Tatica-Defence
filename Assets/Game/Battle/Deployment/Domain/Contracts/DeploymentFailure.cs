namespace Tatica.Battle.Deployment.Domain.Contracts
{
    /// <summary>소환수를 놓지 못한 이유.</summary>
    public enum DeploymentFailure
    {
        None,

        /// <summary>정비 중이 아니다.</summary>
        NotInMaintenance,

        /// <summary>앞선 이동이나 합성을 아직 알리는 중이다.</summary>
        InProgress,

        /// <summary>대기석과 전장 어디에도 없는 소환수다.</summary>
        UnitNotFound,

        CellNotFound,

        /// <summary>이미 그 칸에 있다.</summary>
        SameCell,

        /// <summary>전장 소환수가 늘어나는데 배치 상한에 이르렀다.</summary>
        LimitReached,
    }
}
