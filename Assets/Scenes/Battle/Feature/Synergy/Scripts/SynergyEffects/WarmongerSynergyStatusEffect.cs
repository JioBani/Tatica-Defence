// ─────────────────────────────────────────────
// WarmongerSynergyStatusEffect: 전쟁기계 시너지 SSE.
// 체력 50% 기준 조건부 방어력 수정자 + IOnActionStateChangedHook으로 사망 시 아군 회복.
// ─────────────────────────────────────────────
using System;
using Common.Data.StatusEffects;
using Common.Data.Synergies;
using Common.Scripts.BubbleMessage;
using Scenes.Battle.Feature.Unit.Defenders;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Infrastructure;
using Tatica.Battle.Units.Application;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;
using UnityEngine;

namespace Scenes.Battle.Feature.Synergy.SynergyEffects
{
    /// <summary>
    /// 전쟁기계 시너지 효과. 체력 50% 이상이면 높은 방어력, 미만이면 낮은 값을 적용한다.
    /// 자신이 다운되면 다른 전쟁기계를 회복시킨다.
    /// </summary>
    public class WarmongerSynergyStatusEffect
        : SynergyStatusEffect<SynergyStatusEffectContext>, IOnActionStateChangedHook
    {
        private const string LowDamageReductionKey = "lowDamageReduction";
        private const string HighDamageReductionKey = "highDamageReduction";
        private const string HealPercentKey = "healPercent";
        private const float HealthThreshold = 0.5f;

        private readonly SummonedUnitRoster _summonedUnitRoster;
        private readonly StatModifierSource _modifierSource = new();

        private float _lowReduction;
        private float _highReduction;
        private float _healPercent;
        private bool _isAboveThreshold;

        /// <param name="summonedUnitRoster">사망 시 회복시킬 소환수를 찾는 명단.</param>
        public WarmongerSynergyStatusEffect(
            StatusEffectAsset definition,
            SummonedUnitRoster summonedUnitRoster) : base(definition)
        {
            _summonedUnitRoster = summonedUnitRoster;
        }

        private UnitStatSheet StatSheet => SynergyContext.Unit.StatSheet;

        protected override void OnSynergyActivated(SynergyTier tier)
        {
            CacheTierValues(tier);

            // 최대 체력만 바뀌어도 체력 비율이 달라지므로 둘 다 구독한다.
            StatSheet.MaxHealth.OnChange += OnHealthRateChanged;
            StatSheet.Health.OnChange += OnHealthRateChanged;

            _isAboveThreshold = ReadIsAboveThreshold();
            ApplyModifier();
        }

        protected override void OnSynergyTierChanged(SynergyTier newTier)
        {
            CacheTierValues(newTier);
            ApplyModifier();
        }

        protected override void OnSynergyDeactivated()
        {
            StatSheet.MaxHealth.OnChange -= OnHealthRateChanged;
            StatSheet.Health.OnChange -= OnHealthRateChanged;
            StatSheet.RemoveModifiers(_modifierSource);
        }

        // ── IOnActionStateChangedHook ──

        /// <summary>자신이 다운되면 그때 전장에 있는 다른 전쟁기계의 회복을 요청한다.</summary>
        public void React(UnitStateChange change, IEffectRequests requests)
        {
            if (IsActive && change.IsEntered && change.State == UnitActionState.Downed)
            {
                RequestHeals(requests);
            }
        }

        // ── 내부 로직 ──

        /// <summary>체력 비율이 변하면 50% 임계값을 재평가한다.</summary>
        private void OnHealthRateChanged(float _)
        {
            bool isAbove = ReadIsAboveThreshold();
            if (isAbove != _isAboveThreshold)
            {
                _isAboveThreshold = isAbove;
                ApplyModifier();
            }
        }

        private bool ReadIsAboveThreshold()
        {
            return StatSheet.Health.Value / StatSheet.MaxHealth.CurrentValue >= HealthThreshold;
        }

        /// <summary>현재 임계값에 맞는 방어력 수정자로 바꾼다.</summary>
        private void ApplyModifier()
        {
            // 받는 피해 감소 스탯 제거(10종 정정)로, 생존하는 경감성 스탯인 방어력에 의탁한다.
            // 방어력은 합연산(Additive) 모드로, Flat 수정자 값이 방어 비율로 직접 합산된다.
            float value = _isAboveThreshold ? _highReduction : _lowReduction;
            StatSheet.SetModifier(UnitStatKind.Defense, _modifierSource, StatModifierType.Flat, value);
        }

        /// <summary>
        /// 다른 전쟁기계마다 최대 체력의 healPercent만큼 회복을 요청한다. 시너지는 판마다 배정하므로 유닛 에셋이 아닌 소환수의 배정을 본다.
        /// 이미 확정된 다운에 대한 반응이므로 실행 전에 이 효과가 걷혀도 회복한다.
        /// </summary>
        private void RequestHeals(IEffectRequests requests)
        {
            if (_summonedUnitRoster == null)
            {
                throw new InvalidOperationException("전쟁기계의 회복 대상을 찾을 소환수 명단이 없다.");
            }

            foreach (Defender defender in _summonedUnitRoster.GetBattleAreaDefenders())
            {
                if (!ReferenceEquals(defender, SynergyContext.Unit) && defender.HasSynergy(Definition))
                {
                    float amount = defender.StatSheet.MaxHealth.CurrentValue * _healPercent;
                    requests.Add(new UnitEffectAction(defender, () => Heal(defender, amount), isIndependent: true));
                }
            }
        }

        private static void Heal(Defender defender, float amount)
        {
            defender.StatSheet.Heal(amount);
            BubbleMessageSpawner.Instance?.SpawnAtWorld(
                $"+{amount:F0}",
                defender.transform.position,
                new BubbleMessageParams(color: Color.green));
        }

        /// <summary>티어 상수를 캐싱한다.</summary>
        private void CacheTierValues(SynergyTier tier)
        {
            _lowReduction = tier.Get(LowDamageReductionKey) ?? 0f;
            _highReduction = tier.Get(HighDamageReductionKey) ?? 0f;
            _healPercent = tier.Get(HealPercentKey) ?? 0.05f;
        }
    }
}
