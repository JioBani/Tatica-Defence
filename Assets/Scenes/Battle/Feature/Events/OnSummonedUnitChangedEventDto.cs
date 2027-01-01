using Common.Scripts.GlobalEventBus;
using Scenes.Battle.Feature.Unit.SummonedUnits;

namespace Scenes.Battle.Feature.Events
{
    public struct OnSummonedUnitChangedEventDto : IGameEvent
    {
        public SummonedUnit SummonedUnit { get; private set; }
        public SummonedUnitChanges Change { get; private set; }

        public OnSummonedUnitChangedEventDto(SummonedUnit summonedUnit, SummonedUnitChanges change)
        {
            SummonedUnit = summonedUnit;
            Change = change;
        }
    }
}
