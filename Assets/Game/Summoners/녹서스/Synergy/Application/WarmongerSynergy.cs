using System;
using Tatica.Battle.Synergies.Application.Contracts;

namespace Tatica.Summoners.Noxus.Synergy.Application
{
    /// <summary>전쟁기계. 보유 소환수는 체력에 따라 방어력을 얻고, 다운되면 다른 전쟁기계를 회복시킨다.</summary>
    public sealed class WarmongerSynergy : ISynergyBehavior
    {
        public const string BehaviorId = "Warmonger";

        private readonly IWarmongerPresentation _presentation;

        public WarmongerSynergy(IWarmongerPresentation presentation)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
        }

        public bool TryCreateEffect(ISynergyEffectHost host, bool isHolder, out ISynergyEffect effect)
        {
            effect = isHolder ? new WarmongerEffect(host, _presentation) : null;
            return isHolder;
        }
    }
}
