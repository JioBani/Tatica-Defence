namespace Tatica.Battle.Deployment.Application.Contracts
{
    /// <summary>다른 기능이 정하는 배치 조건.</summary>
    public interface IDeploymentConditions
    {
        bool IsMaintenance { get; }

        int DeploymentLimit { get; }
    }
}
