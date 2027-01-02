using Tatica.Shared;
using Tatica.Shared.Infrastructure;

namespace Tatica.Battle.Units.Infrastructure.Contracts
{
    public struct SummonedUnitDragged : IGameEvent
    {
        public SummonedUnitDragged(SummonedUnit summonedUnit, DragState state)
        {
            SummonedUnit = summonedUnit;
            State = state;
        }

        public SummonedUnit SummonedUnit { get; }

        public DragState State { get; }
    }
}
