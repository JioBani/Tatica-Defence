using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Shared;

namespace Tatica.Battle.Synergies.Infrastructure.Contracts
{
    /// <summary>
    /// 시너지 하나의 수와 활성 티어를 에셋의 티어로 보여 준다. 화면, QA와 효과는 읽고 구독하기만 한다.
    /// 판정은 SynergySession이 하고, 확정된 상태는 ISynergyStateView로만 들어온다.
    /// </summary>
    public sealed class SynergyActivation : ISynergyStateView
    {
        private readonly RxValue<SynergyTier?> _activeTier = new(null);

        public SynergyActivation(SynergyAsset definition)
        {
            Definition = definition;
        }

        /// <summary>이 시너지의 정의 데이터.</summary>
        public SynergyAsset Definition { get; }

        /// <summary>전장에 있는 서로 다른 소환수 종류의 수.</summary>
        public int Count { get; private set; }

        /// <summary>현재 활성 티어. 필요 수에 못 미치면 Value가 null이다.</summary>
        public IReadOnlyRxValue<SynergyTier?> ActiveTier => _activeTier;

        void ISynergyStateView.Show(ISynergyState state)
        {
            Count = state.Count;
            _activeTier.Value = state.IsActive ? Definition.Tiers[state.ActiveTierIndex] : (SynergyTier?)null;
        }
    }
}
