using System.Collections.Generic;
using Common.Scripts.GlobalEventBus;
using Scenes.Battle.Feature.Unit.SummonedUnits;
using Tatica.Battle.Deployment.Domain.Contracts;

namespace Scenes.Battle.Feature.Events
{
    /// <summary>소환수의 배치가 바뀌었음을 알린다. 자리를 바꾼 두 소환수는 한 이벤트에 함께 담는다.</summary>
    public struct OnSummonedUnitPlacementChangedEventDto : IGameEvent
    {
        public OnSummonedUnitPlacementChangedEventDto(params (SummonedUnit unit, Placement placement)[] changes)
        {
            Changes = changes;
        }

        public IReadOnlyList<(SummonedUnit unit, Placement placement)> Changes { get; }
    }
}
