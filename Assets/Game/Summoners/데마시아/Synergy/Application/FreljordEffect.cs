using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Components;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Synergies;
using Tatica.Content.Units;

namespace Tatica.Summoners.Demacia.Synergy.Application
{
    /// <summary>적중한 대상의 이동 속도를 잠시 낮춘다. 다시 맞으면 겹치지 않고 남은 시간만 되돌린다.</summary>
    public sealed class FreljordEffect : SynergyReactionEffect<AttackHit>
    {
        private const float DefaultSlowDuration = 3f;

        /// <summary>대상마다 마지막에 건 둔화. 시간이 지나거나 대상이 전장을 떠나 끝난 것도 남아 있을 수 있다.</summary>
        private readonly Dictionary<UnitSpawnId, ITimedStatModifier> _slows = new Dictionary<UnitSpawnId, ITimedStatModifier>();

        private float _slowPercent;
        private float _slowDuration;

        public FreljordEffect(ISynergyEffectHost host) : base(host)
        {
        }

        protected override void OnActivate(SynergyTierDefinition tier)
        {
            ReadTier(tier);
        }

        protected override void OnChangeTier(SynergyTierDefinition tier)
        {
            ReadTier(tier);

            // 끝난 둔화에 다시 적용하면 걷을 시점이 없다.
            foreach (ITimedStatModifier slow in GetActiveSlows())
            {
                slow.ChangeValue(-_slowPercent);
            }
        }

        /// <summary>둔화는 이 효과에 종속되므로 함께 걷는다.</summary>
        protected override void OnDeactivate()
        {
            ITimedStatModifier[] active = GetActiveSlows();
            _slows.Clear();
            foreach (ITimedStatModifier slow in active)
            {
                slow.Remove();
            }
        }

        protected override void OnReact(AttackHit hit, IEffectRequests requests)
        {
            float percent = _slowPercent;
            float duration = _slowDuration;
            requests.Add(Host.CreateAction(hit.Target, target => ApplySlow(hit.Target, target, percent, duration)));
        }

        private void ApplySlow(UnitSpawnId id, IEffectTarget target, float percent, float duration)
        {
            if (_slows.TryGetValue(id, out ITimedStatModifier existing) && existing.IsActive)
            {
                existing.Refresh(duration);
            }
            else
            {
                ForgetEndedSlows();
                _slows[id] = target.ApplyTimedModifier(UnitStatKind.MoveSpeed, StatModifierType.Percent, -percent, duration);
            }
        }

        private ITimedStatModifier[] GetActiveSlows()
        {
            return _slows.Values.Where(slow => slow.IsActive).ToArray();
        }

        /// <summary>대상의 번호는 스폰마다 달라서 지우지 않으면 전장이 길어질수록 쌓인다.</summary>
        private void ForgetEndedSlows()
        {
            UnitSpawnId[] ended = _slows.Where(slow => !slow.Value.IsActive).Select(slow => slow.Key).ToArray();
            foreach (UnitSpawnId id in ended)
            {
                _slows.Remove(id);
            }
        }

        private void ReadTier(SynergyTierDefinition tier)
        {
            _slowPercent = tier.Find("slowPercent") ?? 0f;
            _slowDuration = tier.Find("slowDuration") ?? DefaultSlowDuration;
        }
    }
}
