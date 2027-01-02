using Tatica.Content.Synergies;

namespace Tatica.Battle.Synergies.Application.Contracts
{
    /// <summary>
    /// 소환수 하나에 건 시너지 효과. 사건에 반응하는 효과는 IEffectReaction도 함께 구현한다.
    /// 시너지가 꺼지거나 소환수가 전장을 떠나면 Deactivate가 한 번 온다.
    /// </summary>
    public interface ISynergyEffect
    {
        /// <summary>꺼져 있던 효과를 켠다.</summary>
        void Activate(SynergyTierDefinition tier);

        /// <summary>켜진 채 단계만 바뀌었다.</summary>
        void ChangeTier(SynergyTierDefinition tier);

        /// <summary>켠 뒤 적용한 것을 모두 되돌린다.</summary>
        void Deactivate();
    }
}
