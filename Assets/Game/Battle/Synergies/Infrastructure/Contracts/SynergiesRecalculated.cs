using System.Collections.Generic;
using Scenes.Battle.Feature.Synergy;
using Tatica.Shared;

namespace Tatica.Battle.Synergies.Infrastructure.Contracts
{
    /// <summary>한 번의 배치 변화로 바뀐 시너지의 수, 티어와 효과가 모두 확정된 뒤 한 번 발행된다.</summary>
    public struct SynergiesRecalculated : IGameEvent
    {
        /// <summary>보유 구성이 바뀐 시너지들.</summary>
        public IReadOnlyList<SynergyActivation> Changed { get; private set; }

        public SynergiesRecalculated(params SynergyActivation[] changed)
        {
            Changed = changed;
        }
    }
}
