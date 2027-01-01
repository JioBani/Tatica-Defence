// ─────────────────────────────────────────────
// ArcanistSynergyStatusEffect: 비전 마법사 시너지 SSE.
// 시너지 보유 유닛의 공격력에 arcanistSpellPower Flat 수정자를 적용한다.
// ─────────────────────────────────────────────
using Common.Data.StatusEffects;
using Common.Data.Synergies;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Scenes.Battle.Feature.Synergy.SynergyEffects
{
    /// <summary>
    /// 비전 마법사 시너지 SSE. 보유 유닛에 arcanistSpellPower 값의 공격력 Flat 수정자를 적용한다.
    /// 티어 상수: "arcanistSpellPower" (25, 50, 70)
    /// </summary>
    public class ArcanistSynergyStatusEffect : SynergyStatusEffect<SynergyStatusEffectContext>
    {
        public ArcanistSynergyStatusEffect(StatusEffectAsset definition) : base(definition) { }
        private const string ArcanistSpellPowerKey = "arcanistSpellPower";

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

        public override void OnRemove()
        {
            base.OnRemove();
            RemoveModifier();
        }

        /// <summary>티어 상수에서 arcanistSpellPower를 읽어 공격력의 Flat 수정자로 설정한다. 값이 없는 티어면 수정자를 걷는다.</summary>
        private void ApplyModifier(SynergyTier tier)
        {
            float? spellPower = tier.Get(ArcanistSpellPowerKey);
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

        /// <summary>이 SSE가 추가한 수정자를 모두 제거한다.</summary>
        private void RemoveModifier()
        {
            SynergyContext.Unit.StatSheet.RemoveModifiers(_modifierSource);
        }
    }
}