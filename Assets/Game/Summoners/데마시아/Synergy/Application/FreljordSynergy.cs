using Tatica.Battle.Synergies.Application.Contracts;

namespace Tatica.Summoners.Demacia.Synergy.Application
{
    /// <summary>프렐요드. 보유 소환수의 공격에 맞은 대상이 느려진다.</summary>
    public sealed class FreljordSynergy : ISynergyBehavior
    {
        public const string BehaviorId = "Freljord";

        public bool TryCreateEffect(ISynergyEffectHost host, bool isHolder, out ISynergyEffect effect)
        {
            effect = isHolder ? new FreljordEffect(host) : null;
            return isHolder;
        }
    }
}
