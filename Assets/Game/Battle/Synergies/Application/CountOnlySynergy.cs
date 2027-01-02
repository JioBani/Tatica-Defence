using Tatica.Battle.Synergies.Application.Contracts;

namespace Tatica.Battle.Synergies.Application
{
    /// <summary>보유 수와 단계만 세고 소환수에게 아무 효과도 걸지 않는 시너지. 효과가 정해지지 않은 소환수 특성이 함께 쓴다.</summary>
    public sealed class CountOnlySynergy : ISynergyBehavior
    {
        public bool TryCreateEffect(ISynergyEffectHost host, bool isHolder, out ISynergyEffect effect)
        {
            effect = null;
            return false;
        }
    }
}
