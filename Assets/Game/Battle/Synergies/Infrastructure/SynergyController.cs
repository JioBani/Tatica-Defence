using System;
using System.Collections.Generic;
using Tatica.Battle.Effects.Infrastructure.Contracts;
using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Effects.Infrastructure;
using Tatica.Content.Synergies.Infrastructure;

namespace Tatica.Battle.Synergies.Infrastructure
{
    /// <summary>
    /// 시너지 하나의 효과를 소환수에게 걸고 걷는다. 누구에게 언제 걸지는 SynergySession이 판정하고 SynergyBinder가 전달한다.
    /// 효과의 내용은 등록된 시너지별 구현이 정한다.
    /// </summary>
    public sealed class SynergyController
    {
        /// <summary>효과를 건 소환수. 풀에서 다시 나온 같은 객체와 섞이지 않도록 꺼낸 건마다 기록한다.</summary>
        private readonly Dictionary<UnitSpawnId, AppliedEffect> _applied = new();
        private readonly ISynergyBehavior _behavior;
        private readonly SpawnedUnits _units;
        private readonly SummonedUnitRoster _roster;
        private readonly BubbleMessageSpawner _messages;

        /// <param name="messages">효과 문구를 띄울 곳. 화면이 없으면 null이고 문구를 표시하지 않는다.</param>
        public SynergyController(
            SynergyActivation activation, ISynergyBehavior behavior,
            SpawnedUnits units, SummonedUnitRoster roster, BubbleMessageSpawner messages)
        {
            _messages = messages;
            Activation = activation ?? throw new ArgumentNullException(nameof(activation));
            _behavior = behavior ?? throw new ArgumentNullException(nameof(behavior));
            _units = units ?? throw new ArgumentNullException(nameof(units));
            _roster = roster;
        }

        /// <summary>이 시너지의 카운트·티어 상태.</summary>
        public SynergyActivation Activation { get; }

        /// <summary>시너지가 켜져 있는 동안 전장의 소환수에게 효과를 건다. 그 소환수에게 줄 효과가 없으면 아무것도 하지 않는다.</summary>
        /// <param name="isHolder">이 시너지를 가진 소환수인지 여부.</param>
        public void Apply(SummonedUnit summonedUnit, bool isHolder)
        {
            SynergyAsset synergy = Activation.Definition;
            StatusEffectAsset definition = isHolder ? synergy.StatusEffectDefinition : synergy.OtherStatusEffectDefinition;
            var host = new SynergyEffectHost(synergy, definition, summonedUnit, _units, _roster, _messages);
            if (_behavior.TryCreateEffect(host, isHolder, out ISynergyEffect effect))
            {
                var statusEffect = new SynergyStatusEffect(definition, Activation, effect);
                summonedUnit.StatusEffectController.Apply(statusEffect, new StatusEffectContext());
                _applied.Add(summonedUnit.SpawnId, new AppliedEffect(summonedUnit.StatusEffectController, statusEffect));
            }
        }

        /// <summary>이 시너지가 건 효과를 즉시 걷는다. 건 효과가 없으면 아무것도 하지 않는다.</summary>
        public void Remove(UnitSpawnId unit)
        {
            if (_applied.Remove(unit, out AppliedEffect applied))
            {
                applied.Controller.RemoveImmediate(applied.Effect);
            }
        }

        private readonly struct AppliedEffect
        {
            public AppliedEffect(StatusEffectController controller, StatusEffect effect)
            {
                Controller = controller;
                Effect = effect;
            }

            public StatusEffectController Controller { get; }

            public StatusEffect Effect { get; }
        }
    }
}
