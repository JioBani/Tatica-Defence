using System.Collections.Generic;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared;

namespace Tatica.Battle.Deployment.Infrastructure.Contracts
{
    /// <summary>소환수의 배치가 바뀌었음을 알린다. 자리를 바꾼 두 소환수는 한 이벤트에 함께 담는다.</summary>
    public struct SummonedUnitPlacementChanged : IGameEvent
    {
        public SummonedUnitPlacementChanged(params (SummonedUnit unit, Placement placement)[] changes)
        {
            Changes = changes;
        }

        public IReadOnlyList<(SummonedUnit unit, Placement placement)> Changes { get; }
    }
}
