using Scenes.Battle.Feature.Unit.SummonedUnits;
using Tatica.Shared;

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
