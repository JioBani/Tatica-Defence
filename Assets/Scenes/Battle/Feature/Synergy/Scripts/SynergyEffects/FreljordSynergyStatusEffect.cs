// ─────────────────────────────────────────────
// FreljordSynergyStatusEffect: 프렐요드 시너지 SSE.
// IOnAttackHitHook을 구현하여 공격 적중 시 대상에게 FreljordFrostEffect(둔화)를 부여한다.
// HookProvider가 이 인터페이스를 감지하여 자동으로 캐싱/해제한다.
// ─────────────────────────────────────────────
using System.Collections.Generic;
using System.Linq;
using Common.Data.StatusEffects;
using Common.Data.Synergies;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Infrastructure;
using UnitType = Scenes.Battle.Feature.Units.Unit;

namespace Scenes.Battle.Feature.Synergy.SynergyEffects
{
    /// <summary>
    /// 프렐요드 시너지 효과. 공격 적중 시 대상에게 서리 둔화를 부여한다.
    /// 티어별 둔화 수치: (2) 20% / (4) 35% / (6) 60%, 지속 3초.
    /// </summary>
    public class FreljordSynergyStatusEffect : SynergyStatusEffect<SynergyStatusEffectContext>, IOnAttackHitHook
    {
        private const string SlowPercentKey = "slowPercent";
        private const string SlowDurationKey = "slowDuration";

        private float _slowPercent;
        private float _slowDuration;

        /// <summary>피해자별로 이 효과가 마지막에 건 둔화. 대상이 풀로 돌아가면 걷히므로 쓰기 전에 IsFrostActive를 확인한다.</summary>
        private readonly Dictionary<UnitType, FreljordFrostEffect> _frostEffects = new();

        public FreljordSynergyStatusEffect(StatusEffectAsset definition) : base(definition) { }

        protected override void OnSynergyActivated(SynergyTier tier)
        {
            CacheTierValues(tier);
        }

        protected override void OnSynergyTierChanged(SynergyTier newTier)
        {
            CacheTierValues(newTier);

            // 끝난 둔화는 목록에 남아 있어도 다시 적용하지 않는다. 적용하면 걷을 시점이 없다.
            foreach (FreljordFrostEffect frostEffect in _frostEffects.Values.Where(IsFrostActive).ToArray())
            {
                frostEffect.UpdateSlowPercent(_slowPercent);
            }
        }

        /// <summary>둔화는 이 효과에 종속되므로 함께 걷는다.</summary>
        protected override void OnSynergyDeactivated()
        {
            FreljordFrostEffect[] active = _frostEffects.Values.Where(IsFrostActive).ToArray();
            _frostEffects.Clear();
            foreach (FreljordFrostEffect frostEffect in active)
            {
                frostEffect.Controller.RemoveImmediate(frostEffect);
            }
        }

        /// <summary>적중한 대상에게 둔화를 걸거나 지속시간을 되돌리도록 요청한다.</summary>
        public void React(AttackContext context, IEffectRequests requests)
        {
            if (IsActive)
            {
                UnitType victim = context.Victim.Unit;
                float percent = _slowPercent;
                float duration = _slowDuration;
                requests.Add(new UnitEffectAction(victim, () => ApplyFrost(victim, percent, duration)));
            }
        }

        private void ApplyFrost(UnitType victim, float percent, float duration)
        {
            if (_frostEffects.TryGetValue(victim, out FreljordFrostEffect existing) && IsFrostActive(existing))
            {
                existing.Refresh(duration);
            }
            else
            {
                var frostEffect = new FreljordFrostEffect(Definition.StatusEffectDefinition, percent, duration);
                victim.StatusEffectController.Apply(frostEffect, new FreljordFrostEffectContext(victim.StatSheet));
                _frostEffects[victim] = frostEffect;
            }
        }

        /// <summary>티어 상수를 캐싱한다.</summary>
        private void CacheTierValues(SynergyTier tier)
        {
            _slowPercent = tier.Get(SlowPercentKey) ?? 0f;
            _slowDuration = tier.Get(SlowDurationKey) ?? 3f;
        }

        /// <summary>대상이 풀로 돌아가면 만료 전에도 걷히므로 적용 중인 컨트롤러가 있는지 함께 본다.</summary>
        private static bool IsFrostActive(FreljordFrostEffect frostEffect)
        {
            return !frostEffect.IsExpired && frostEffect.Controller != null;
        }
    }
}
