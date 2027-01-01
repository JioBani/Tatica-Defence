using System;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Deployment.Application.Contracts
{
    /// <summary>소환수의 칸을 조회하고 바꾼다. 드래그, QA, 소환과 제거가 모두 이 행동을 쓴다.</summary>
    public interface IDeployment
    {
        bool HasBenchSpace { get; }

        int GetCount(Placement placement);

        /// <summary>소환수가 놓인 칸. 놓이지 않았으면 null이다.</summary>
        CellId? FindCell(UnitSpawnId unit);

        /// <summary>칸을 차지한 소환수. 빈 칸이면 UnitSpawnId.None이다.</summary>
        UnitSpawnId FindOccupant(CellId cell);

        /// <summary>소환수가 놓인 칸의 위치 순서. 위쪽, 같은 높이면 왼쪽이 앞선다.</summary>
        int GetOrder(UnitSpawnId unit);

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
