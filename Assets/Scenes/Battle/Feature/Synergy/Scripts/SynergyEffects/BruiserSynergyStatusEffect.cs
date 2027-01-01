// ─────────────────────────────────────────────
// BruiserSynergyStatusEffect: 난동꾼 시너지. 보유 유닛의 MaxHealth에 티어별 % 수정자를 적용한다.
// ─────────────────────────────────────────────
using Common.Data.StatusEffects;
using Common.Data.Synergies;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Scenes.Battle.Feature.Synergy.SynergyEffects
{
    /// <summary>
    /// 난동꾼 시너지 효과. MaxHealth에 티어별 % 수정자를 적용한다.
    /// 티어 상수: "healthPercent" (0.25, 0.40, 0.60)
    /// </summary>
    public class BruiserSynergyStatusEffect : SynergyStatusEffect<SynergyStatusEffectContext>
    {
        public BruiserSynergyStatusEffect(StatusEffectAsset definition) : base(definition) { }
        private const string HealthPercentKey = "healthPercent";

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

        /// <summary>
        /// 티어 상수에서 healthPercent를 읽어 MaxHealth의 Percent 수정자로 설정한다. 값이 없는 티어면 수정자를 걷는다.
        /// 이전 수정자를 먼저 걷으면 최대 체력이 잠시 줄어 현재 체력이 깎이므로 한 번에 바꾼다.
        /// </summary>
        private void ApplyModifier(SynergyTier tier)
        {
            float? percent = tier.Get(HealthPercentKey);
            if (percent.HasValue)
            {
                SynergyContext.Unit.StatSheet.SetModifier(
                    UnitStatKind.MaxHealth, _modifierSource, StatModifierType.Percent, percent.Value);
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
