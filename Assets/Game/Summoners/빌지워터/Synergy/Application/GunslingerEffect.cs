using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Components;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Synergies;
using Tatica.Content.Units;

namespace Tatica.Summoners.Bilgewater.Synergy.Application
{
    /// <summary>
    /// 공격력을 비율로 늘리고 적중 4회마다 그 대상에게 추가 피해를 입힌다.
    /// 기본 공격, 스킬과 다른 효과의 추가 피해를 모두 세고 이 효과가 준 추가 피해만 세지 않는다.
    /// </summary>
    public sealed class GunslingerEffect : SynergyReactionEffect<AttackHit>
    {
        private const int HitsPerExtraDamage = 4;

        private readonly IGunslingerPresentation _presentation;

        private float _extraDamage;
        private int _hitCount;

        public GunslingerEffect(ISynergyEffectHost host, IGunslingerPresentation presentation) : base(host)
        {
            _presentation = presentation;
        }

        protected override void OnActivate(SynergyTierDefinition tier)
        {
            _hitCount = 0;
            ApplyTier(tier);
        }

        protected override void OnChangeTier(SynergyTierDefinition tier)
        {
            ApplyTier(tier);
        }

        protected override void OnDeactivate()
        {
            Host.RemoveModifiers();
        }

        /// <summary>자기 추가 피해는 반응 대기열이 알리지 않으므로 여기서 거르지 않는다.</summary>
        protected override void OnReact(AttackHit hit, IEffectRequests requests)
        {
            _hitCount++;
            if (_hitCount >= HitsPerExtraDamage)
            {
                _hitCount = 0;
                var extra = new AttackHit(hit.Attacker, hit.Target, _extraDamage, AttackCause.ExtraDamage, Key);
                requests.Add(Host.CreateAction(hit.Target, target => DealExtraDamage(target, extra)));
            }
        }

        private void DealExtraDamage(IEffectTarget target, AttackHit extra)
        {
            target.TakeHit(extra);
            _presentation.ShowExtraDamage(target, extra.Damage);
        }

        private void ApplyTier(SynergyTierDefinition tier)
        {
            _extraDamage = tier.Find("extraDamage") ?? 0f;
            Host.SetModifier(UnitStatKind.Attack, StatModifierType.Percent, tier.Find("attackPercent") ?? 0f);
        }
    }
}
