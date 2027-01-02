using System;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Infrastructure.Contracts;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Content.Effects.Infrastructure;
using Tatica.Content.Synergies.Infrastructure;

namespace Tatica.Battle.Synergies.Infrastructure
{
    /// <summary>
    /// 소환수에 걸린 시너지 효과를 상태 효과의 수명에 연결한다. 시너지의 활성 단계를 구독해 효과를 켜고 끄며, 내용은 시너지별 구현이 정한다.
    /// </summary>
    public sealed class SynergyStatusEffect : StatusEffect, IEffectReactionSource
    {
        private readonly SynergyActivation _activation;
        private readonly ISynergyEffect _effect;

        /// <summary>효과를 켠 뒤 아직 끄지 않았는지 나타낸다.</summary>
        private bool _isActive;

        public SynergyStatusEffect(StatusEffectAsset definition, SynergyActivation activation, ISynergyEffect effect)
            : base(definition)
        {
            _activation = activation ?? throw new ArgumentNullException(nameof(activation));
            _effect = effect ?? throw new ArgumentNullException(nameof(effect));
        }

        public IEffectReaction<TEvent> FindReaction<TEvent>()
        {
            return _effect as IEffectReaction<TEvent>;
        }

        public override void OnApply(StatusEffectContext context)
        {
            _activation.ActiveTier.OnChange += HandleActiveTierChanged;
            HandleActiveTierChanged(_activation.ActiveTier.Value);
        }

        public override void OnRemove()
        {
            _activation.ActiveTier.OnChange -= HandleActiveTierChanged;
            Deactivate();
        }

        /// <summary>티어에 맞춰 효과를 켜고 끈다. 꺼져도 SE를 걷는 것은 이 효과를 건 SynergyController가 한다.</summary>
        private void HandleActiveTierChanged(SynergyTier? tier)
        {
            if (tier == null)
            {
                Deactivate();
            }
            else if (_isActive)
            {
                _effect.ChangeTier(tier.Value.CreateDefinition());
            }
            else
            {
                _isActive = true;
                _effect.Activate(tier.Value.CreateDefinition());
            }
        }

        private void Deactivate()
        {
            if (_isActive)
            {
                _isActive = false;
                _effect.Deactivate();
            }
        }
    }
}
