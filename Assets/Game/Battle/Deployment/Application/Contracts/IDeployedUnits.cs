using System;
using System.Collections.Generic;
using Tatica.Battle.Deployment.Domain.Contracts;

namespace Tatica.Battle.Deployment.Application.Contracts
{
    /// <summary>확정한 배치를 씬의 소환수에 나타낸다.</summary>
    public interface IDeployedUnits
    {
        /// <summary>모든 소환수를 새 칸에 세운다. 돌려준 동작은 함께 바뀐 배치를 한 번에 알린다.</summary>
        Action Show(IReadOnlyList<UnitPlacement> placements);
    }
}
