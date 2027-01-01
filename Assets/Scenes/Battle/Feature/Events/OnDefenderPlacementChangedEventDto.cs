using Common.Scripts.GlobalEventBus;
using Scenes.Battle.Feature.Unit.Defenders;

namespace Scenes.Battle.Feature.Events
{
    public struct OnDefenderPlacementChangedEventDto : IGameEvent
    {
        public OnDefenderPlacementChangedEventDto(Defender defender, Placement placement, bool isSwapPending = false)
        {
            this.defender = defender;
            this.placement = placement;
            this.isSwapPending = isSwapPending;
        }

        public Defender defender { get; private set; }
        public Placement placement { get; private set; }

        /// <summary>자리를 내준 상대의 이동이 바로 이어지는지 여부. 교환 전체를 한 번의 변경으로 다룰 때 쓴다.</summary>
        public bool isSwapPending { get; private set; }
    }
}
