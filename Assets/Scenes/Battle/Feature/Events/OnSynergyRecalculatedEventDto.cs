using System.Collections.Generic;
using Common.Scripts.GlobalEventBus;
using Scenes.Battle.Feature.Synergy;

namespace Scenes.Battle.Feature.Events
{
    /// <summary>한 번의 배치 변화로 바뀐 시너지의 수, 티어와 효과가 모두 확정된 뒤 한 번 발행된다.</summary>
    public struct OnSynergyRecalculatedEventDto : IGameEvent
    {
        /// <summary>보유 구성이 바뀐 시너지들.</summary>
        public IReadOnlyList<SynergyActivation> Changed { get; private set; }

        public OnSynergyRecalculatedEventDto(params SynergyActivation[] changed)
        {
            Changed = changed;
        }
    }
}
