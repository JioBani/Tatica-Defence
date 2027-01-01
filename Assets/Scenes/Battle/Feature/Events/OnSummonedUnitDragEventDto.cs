using Common.Scripts.Draggable;
using Common.Scripts.GlobalEventBus;
using Scenes.Battle.Feature.Unit.SummonedUnits;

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
