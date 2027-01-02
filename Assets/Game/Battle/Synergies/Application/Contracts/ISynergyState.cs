using Tatica.Content.Synergies;

namespace Tatica.Battle.Synergies.Application.Contracts
{
    /// <summary>시너지 하나의 현재 상태를 읽는 창구.</summary>
    public interface ISynergyState
    {
        SynergyDefinition Definition { get; }

        /// <summary>전장에 있는 서로 다른 소환수 종류의 수.</summary>
        int Count { get; }

        bool IsActive { get; }

        /// <summary>0부터 세는 켜진 단계의 위치. 켜지지 않았으면 -1이다.</summary>
        int ActiveTierIndex { get; }
    }
}
