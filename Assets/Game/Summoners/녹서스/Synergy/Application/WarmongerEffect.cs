using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Components;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Synergies;
using Tatica.Content.Units;

namespace Tatica.Summoners.Noxus.Synergy.Application
{
    /// <summary>체력이 절반 이상이면 높은 방어력을, 미만이면 낮은 방어력을 준다. 자신이 다운되면 다른 전쟁기계를 회복시킨다.</summary>
    public sealed class WarmongerEffect : SynergyReactionEffect<UnitStateChange>
    {
        private const float HealthThreshold = 0.5f;
        private const float DefaultHealPercent = 0.05f;

        private readonly IWarmongerPresentation _presentation;

        private float _lowDefense;
        private float _highDefense;
        private float _healPercent;
        private bool _isAboveThreshold;

        public WarmongerEffect(ISynergyEffectHost host, IWarmongerPresentation presentation) : base(host)
        {
            _presentation = presentation;
        }

        protected override void OnActivate(SynergyTierDefinition tier)
        {
            ReadTier(tier);

            // 최대 체력만 바뀌어도 체력 비율이 달라지므로 둘 다 구독한다.
            Host.Stats.MaxHealth.OnChange += HandleHealthRateChanged;
            Host.Stats.Health.OnChange += HandleHealthRateChanged;

            _isAboveThreshold = ReadIsAboveThreshold();
            ApplyDefense();
        }

        protected override void OnChangeTier(SynergyTierDefinition tier)
        {
            ReadTier(tier);
            ApplyDefense();
        }

        protected override void OnDeactivate()
        {
            Host.Stats.MaxHealth.OnChange -= HandleHealthRateChanged;
            Host.Stats.Health.OnChange -= HandleHealthRateChanged;
            Host.RemoveModifiers();
        }

        /// <summary>이미 확정된 다운에 대한 반응이므로 실행 전에 이 효과가 걷혀도 회복한다.</summary>
        protected override void OnReact(UnitStateChange change, IEffectRequests requests)
        {
            if (change.IsEntered && change.State == UnitActionState.Downed)
            {
                foreach (ISynergyHolder ally in Host.GetOtherHolders())
                {
                    float amount = ally.Stats.MaxHealth.CurrentValue * _healPercent;
                    requests.Add(Host.CreateAction(ally.Id, target => Heal(target, amount), isIndependent: true));
                }
            }
        }

        private void Heal(IEffectTarget target, float amount)
        {
            target.Heal(amount);
            _presentation.ShowHeal(target, amount);
        }

        private void HandleHealthRateChanged(float _)
        {
            bool isAbove = ReadIsAboveThreshold();
            if (isAbove != _isAboveThreshold)
            {
                _isAboveThreshold = isAbove;
                ApplyDefense();
            }
        }

        private bool ReadIsAboveThreshold()
        {
            return Host.Stats.Health.Value / Host.Stats.MaxHealth.CurrentValue >= HealthThreshold;
        }

        private void ApplyDefense()
        {
            // 방어력은 비율을 그대로 더하는 능력치라서 Flat으로 준다.
            Host.SetModifier(
                UnitStatKind.Defense, StatModifierType.Flat, _isAboveThreshold ? _highDefense : _lowDefense);
        }

        private void ReadTier(SynergyTierDefinition tier)
        {
            _lowDefense = tier.Find("lowDamageReduction") ?? 0f;
            _highDefense = tier.Find("highDamageReduction") ?? 0f;
            _healPercent = tier.Find("healPercent") ?? DefaultHealPercent;
        }
    }
}
