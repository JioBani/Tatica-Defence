namespace Tatica.Battle.Synergies.Application.Contracts
{
    /// <summary>시너지의 실행 구현. 누구에게 어떤 효과를 주는지 정한다. 켜고 끄는 시점은 시너지 판정이 정한다.</summary>
    public interface ISynergyBehavior
    {
        /// <summary>소환수 하나에 걸 효과를 만든다. 이 소환수에게 줄 효과가 없으면 false다.</summary>
        /// <param name="isHolder">시너지를 가진 소환수면 true. 전장의 다른 소환수에게도 효과를 줄 수 있다.</param>
        bool TryCreateEffect(ISynergyEffectHost host, bool isHolder, out ISynergyEffect effect);
    }
}
