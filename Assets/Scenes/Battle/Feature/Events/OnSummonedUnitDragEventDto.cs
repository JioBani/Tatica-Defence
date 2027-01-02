using Scenes.Battle.Feature.Unit.SummonedUnits;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;

namespace Scenes.Battle.Feature.Events
{
    public struct OnSummonedUnitDragEventDto : IGameEvent
    {
        public OnSummonedUnitDragEventDto(SummonedUnit summonedUnit, DragState state)
        {
            SummonedUnit = summonedUnit;
            State = state;
        }

        public SummonedUnit SummonedUnit { get; }

        public DragState State { get; }
    }
}
