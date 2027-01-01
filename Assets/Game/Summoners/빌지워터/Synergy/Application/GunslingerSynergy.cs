using System;
using Tatica.Battle.Synergies.Application.Contracts;

namespace Tatica.Summoners.Bilgewater.Synergy.Application
{
    /// <summary>총잡이. 보유 소환수의 공격력이 늘고 적중 4회마다 추가 피해를 입힌다.</summary>
    public sealed class GunslingerSynergy : ISynergyBehavior
    {
        public const string BehaviorId = "Gunslinger";

        private readonly IGunslingerPresentation _presentation;

        public GunslingerSynergy(IGunslingerPresentation presentation)
        {
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
        }

        public bool TryCreateEffect(ISynergyEffectHost host, bool isHolder, out ISynergyEffect effect)
        {
            effect = isHolder ? new GunslingerEffect(host, _presentation) : null;
            return isHolder;
        }
    }
}
