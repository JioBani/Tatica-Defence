using System;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Deployment.Application.Contracts
{
    /// <summary>
    /// 소환수의 칸을 바꾼다. 드래그, QA, 소환과 제거가 모두 이 행동을 쓴다.
    /// 칸을 바꾸는 곳만 받고, 읽기만 하면 IDeploymentStatus를 받는다.
    /// </summary>
    public interface IDeployment : IDeploymentStatus
    {
        /// <summary>
        /// 플레이어가 소환수를 칸에 놓는다. 전장 칸의 소환수를 강화할 수 있으면 강화하고, 아니면 옮기거나 자리를 바꾼다.
        /// </summary>
        bool TryPlace(UnitSpawnId unit, CellId target, out DeploymentFailure failure);

        /// <summary>새 소환수를 첫 번째 빈 대기석에 놓는다. 돌려준 동작을 호출해야 배치가 알려진다.</summary>
        Action AddToBench(UnitSpawnId unit);

        /// <summary>소환수의 칸을 비운다. 제거 알림은 보유 목록이 맡는다.</summary>
        void Remove(UnitSpawnId unit);
    }
}
