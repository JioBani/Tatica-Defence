// ─────────────────────────────────────────────
// ArcanistSpellPowerEffect: 비전 마법사 시너지의 부수 효과.
// 시너지 비보유 유닛의 공격력에 spellPower Flat 수정자를 적용한다.
// SSE가 아니므로 시너지 소속 정체성을 나타내지 않는다.
// ─────────────────────────────────────────────
using Common.Data.StatusEffects;
using Common.Data.Synergies;
using Common.Scripts.StatusEffect;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Scenes.Battle.Feature.Synergy.SynergyEffects
{
    /// <summary>
    /// 비전 마법사 시너지의 부수 효과. 비보유 유닛에 spellPower 값의 공격력 Flat 수정자를 적용한다.
    /// TierLinkedStatusEffect를 상속하여 ActiveTier 구독으로 생명주기를 자동 관리한다.
    /// 티어 상수: "spellPower" (15, 20, 35)
    /// </summary>
    public class ArcanistSpellPowerEffect : TierLinkedStatusEffect<TierLinkedStatusEffectContext>
    {
        public ArcanistSpellPowerEffect(StatusEffectAsset definition) : base(definition) { }
        private const string SpellPowerKey = "spellPower";

        private readonly StatModifierSource _modifierSource = new();

        protected override void OnTierActivated(SynergyTier tier)
        {
            ApplyModifier(tier);
        }

        protected override void OnTierChanged(SynergyTier newTier)
        {
            ApplyModifier(newTier);
        }

        protected override void OnTierDeactivated()
        {
            RemoveModifier();
        }

        public override void OnRemove()
        {
            base.OnRemove();
            RemoveModifier();
        }

        /// <summary>티어 상수에서 spellPower를 읽어 공격력의 Flat 수정자로 설정한다. 값이 없는 티어면 수정자를 걷는다.</summary>
        private void ApplyModifier(SynergyTier tier)
        {
            float? spellPower = tier.Get(SpellPowerKey);
            if (spellPower.HasValue)
            {
                TierContext.Unit.StatSheet.SetModifier(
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
            TierContext.Unit.StatSheet.RemoveModifiers(_modifierSource);
        }
    }
}