using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Deployment.Application.Contracts
{
    /// <summary>소환수가 놓인 칸을 읽는 창구. 표시하거나 조건으로만 쓰는 곳은 이 계약을 받는다.</summary>
    public interface IDeploymentStatus
    {
        bool HasBenchSpace { get; }

        int GetCount(Placement placement);

        /// <summary>소환수가 놓인 칸. 놓이지 않았으면 null이다.</summary>
        CellId? FindCell(UnitSpawnId unit);

        /// <summary>칸을 차지한 소환수. 빈 칸이면 UnitSpawnId.None이다.</summary>
        UnitSpawnId FindOccupant(CellId cell);

        /// <summary>소환수가 놓인 칸의 위치 순서. 위쪽, 같은 높이면 왼쪽이 앞선다.</summary>
        int GetOrder(UnitSpawnId unit);
    }
}
