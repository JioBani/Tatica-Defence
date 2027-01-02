using Tatica.Battle.Deployment.Domain.Contracts;
using UnityEngine;

namespace Tatica.Battle.Deployment.Infrastructure.Contracts
{
    /// <summary>씬의 칸을 배치가 쓰는 번호로 바꾼다.</summary>
    public interface IDeploymentCells
    {
        /// <summary>씬의 칸에 매긴 번호. 배치에 쓰는 칸이 아니면 예외를 던진다.</summary>
        CellId GetCellId(Transform cell);
    }
}
