// ─────────────────────────────────────────────
// ArcanistSpellPowerEffect: 비전 마법사 시너지의 부수 효과.
// 시너지 비보유 유닛의 공격력에 spellPower Flat 수정자를 적용한다.
// ─────────────────────────────────────────────
using Common.Data.StatusEffects;
using Common.Data.Synergies;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Scenes.Battle.Feature.Synergy.SynergyEffects
{
    /// <summary>
    /// 비전 마법사 시너지의 부수 효과. 비보유 유닛에 spellPower 값의 공격력 Flat 수정자를 적용한다.
    /// 티어 상수: "spellPower" (15, 20, 35)
    /// </summary>
    public class ArcanistSpellPowerEffect : SynergyStatusEffect<SynergyStatusEffectContext>
    {
        public ArcanistSpellPowerEffect(StatusEffectAsset definition) : base(definition) { }
        private const string SpellPowerKey = "spellPower";

        private readonly StatModifierSource _modifierSource = new();

        protected override void OnSynergyActivated(SynergyTier tier)
        {
            ApplyModifier(tier);
        }

        protected override void OnSynergyTierChanged(SynergyTier newTier)
        {
            ApplyModifier(newTier);
        }

        protected override void OnSynergyDeactivated()
        {
            RemoveModifier();
        }

        /// <summary>티어 상수에서 spellPower를 읽어 공격력의 Flat 수정자로 설정한다. 값이 없는 티어면 수정자를 걷는다.</summary>
        private void ApplyModifier(SynergyTier tier)
        {
            float? spellPower = tier.Get(SpellPowerKey);
            if (spellPower.HasValue)
            {
                SynergyContext.Unit.StatSheet.SetModifier(
                    UnitStatKind.Attack, _modifierSource, StatModifierType.Flat, spellPower.Value);
            }
            else
            {
                RemoveModifier();
            }
        }

        /// <summary>이 SE가 추가한 수정자를 모두 제거한다.</summary>
        private void RemoveModifier()
        {
            SynergyContext.Unit.StatSheet.RemoveModifiers(_modifierSource);
        }
    }
}
