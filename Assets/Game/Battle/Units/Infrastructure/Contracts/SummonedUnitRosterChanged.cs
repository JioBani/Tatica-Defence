using Tatica.Shared;

namespace Tatica.Battle.Units.Infrastructure.Contracts
{
    public struct SummonedUnitRosterChanged : IGameEvent
    {
        public SummonedUnit SummonedUnit { get; private set; }
        public SummonedUnitChanges Change { get; private set; }

        public SummonedUnitRosterChanged(SummonedUnit summonedUnit, SummonedUnitChanges change)
        {
            SummonedUnit = summonedUnit;
            Change = change;
        }
    }
}
