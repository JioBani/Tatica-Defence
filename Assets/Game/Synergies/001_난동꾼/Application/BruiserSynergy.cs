using Tatica.Battle.Effects.Components;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Tatica.Synergies.Bruiser.Application
{
    /// <summary>난동꾼. 보유 소환수의 최대 체력을 단계별 비율만큼 늘린다.</summary>
    public sealed class BruiserSynergy : ISynergyBehavior
    {
        public const string BehaviorId = "Bruiser";

        public bool TryCreateEffect(ISynergyEffectHost host, bool isHolder, out ISynergyEffect effect)
        {
            effect = isHolder
                ? new TierStatModifier(host, UnitStatKind.MaxHealth, StatModifierType.Percent, "healthPercent")
                : null;
            return isHolder;
        }
    }
}
