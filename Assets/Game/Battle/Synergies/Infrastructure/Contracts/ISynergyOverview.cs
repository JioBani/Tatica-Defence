using System.Collections.Generic;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Content.Units.Infrastructure;

namespace Tatica.Battle.Synergies.Infrastructure.Contracts
{
    /// <summary>화면이 읽는 이번 편성의 시너지. 첫 화면의 Start보다 먼저 정해진다.</summary>
    public interface ISynergyOverview
    {
        /// <summary>시너지마다의 현재 수와 티어.</summary>
        IReadOnlyDictionary<SynergyAsset, SynergyActivation> SynergyActivations { get; }

        /// <summary>시너지마다 그 시너지를 가진 소환수. 가진 소환수가 없는 시너지는 키가 없다.</summary>
        IReadOnlyDictionary<SynergyAsset, IReadOnlyList<UnitLoadoutAsset>> SynergyMembers { get; }
    }
}
