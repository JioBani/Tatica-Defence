using System;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Domain.Contracts;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Content.Synergies;

namespace Tatica.Battle.Effects.Components
{
    /// <summary>사건에 반응하는 시너지 효과의 기반. 시너지가 켜져 있는 동안의 사건만 넘긴다.</summary>
    /// <typeparam name="TEvent">반응할 사건의 값.</typeparam>
    public abstract class SynergyReactionEffect<TEvent> : ISynergyEffect, IEffectReaction<TEvent>
    {
        private bool _isActive;

        protected SynergyReactionEffect(ISynergyEffectHost host)
        {
            Host = host ?? throw new ArgumentNullException(nameof(host));
        }

        public EffectKey Key => Host.Key;

        /// <summary>지금의 시너지 효과는 순서를 바꿔도 결과가 같다.</summary>
        public int Priority => 0;

        protected ISynergyEffectHost Host { get; }

        public void Activate(SynergyTierDefinition tier)
        {
            _isActive = true;
            OnActivate(tier);
        }

        public void ChangeTier(SynergyTierDefinition tier)
        {
            OnChangeTier(tier);
        }

        public void Deactivate()
        {
            _isActive = false;
            OnDeactivate();
        }

        public void React(TEvent battleEvent, IEffectRequests requests)
        {
            if (_isActive)
            {
                OnReact(battleEvent, requests);
            }
        }

        protected abstract void OnActivate(SynergyTierDefinition tier);

        protected abstract void OnChangeTier(SynergyTierDefinition tier);

        protected abstract void OnDeactivate();

        /// <summary>판정만 하고 유닛을 바꾸는 일은 requests에 맡긴다.</summary>
        protected abstract void OnReact(TEvent battleEvent, IEffectRequests requests);
    }
}
