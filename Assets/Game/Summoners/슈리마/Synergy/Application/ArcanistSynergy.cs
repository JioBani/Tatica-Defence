using Tatica.Battle.Effects.Components;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Tatica.Summoners.Shurima.Synergy.Application
{
    /// <summary>비전 마법사. 켜져 있는 동안 전장의 모든 소환수가 공격력을 얻고, 비전 마법사는 더 큰 전용 수치를 얻는다.</summary>
    public sealed class ArcanistSynergy : ISynergyBehavior
    {
        public const string BehaviorId = "Arcanist";

        public bool TryCreateEffect(ISynergyEffectHost host, bool isHolder, out ISynergyEffect effect)
        {
            effect = new TierStatModifier(
                host, UnitStatKind.Attack, StatModifierType.Flat, isHolder ? "arcanistSpellPower" : "spellPower");
            return true;
        }
    }
}
