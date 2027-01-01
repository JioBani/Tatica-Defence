using Common.Scripts.GlobalEventBus;
using Scenes.Battle.Feature.Unit.SummonedUnits;

namespace Scenes.Battle.Feature.Events
{
    /// <summary>소환수의 승급이나 강화가 끝나면 발행되는 이벤트.</summary>
    public struct OnSummonedUnitFusedEventDto : IGameEvent
    {
        /// <summary>승급하거나 강화된 소환수</summary>
        public SummonedUnit Survivor;

        /// <summary>합성 후 성급</summary>
        public int NewStar;

        public OnSummonedUnitFusedEventDto(SummonedUnit survivor, int newStar)
        {
            Survivor = survivor;
            NewStar = newStar;
        }
    }
}
