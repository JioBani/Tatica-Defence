using System;
using System.Collections.Generic;
using Common.Data.Synergies;
using Common.Scripts.StatusEffect;
using Scenes.Battle.Feature.Unit.Defenders;
using Tatica.Battle.Units.Domain.Contracts;

namespace Scenes.Battle.Feature.Synergy
{
    /// <summary>
    /// 시너지 하나의 효과를 소환수에게 걸고 걷는다. 누구에게 언제 걸지는 SynergySession이 판정하고 SynergyBinder가 전달한다.
    /// 새 효과가 필요한 시너지는 상속해서 만들고 BattleSynergies에 동작 키로 등록한다.
    /// </summary>
    public abstract class SynergyController
    {
        /// <summary>효과를 건 소환수. 풀에서 다시 나온 같은 객체와 섞이지 않도록 꺼낸 건마다 기록한다.</summary>
        private readonly Dictionary<UnitSpawnId, AppliedEffect> _applied = new();

        protected SynergyController(SynergyActivation activation)
        {
            Activation = activation ?? throw new ArgumentNullException(nameof(activation));
        }

        /// <summary>이 시너지의 카운트·티어 상태.</summary>
        public SynergyActivation Activation { get; }

        /// <summary>이 시너지의 정의 데이터.</summary>
        protected SynergyAsset Definition => Activation.Definition;

        /// <summary>시너지가 켜져 있는 동안 전장의 소환수에게 효과를 건다.</summary>
        /// <param name="isHolder">이 시너지를 가진 소환수인지 여부.</param>
        public void Apply(Defender defender, bool isHolder)
        {
            StatusEffect effect = isHolder ? ApplyToHolder(defender) : ApplyToOther(defender);
            if (effect != null)
            {
                _applied.Add(defender.SpawnId, new AppliedEffect(defender.StatusEffectController, effect));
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

        /// <summary>이 시너지를 가진 소환수에게 줄 SSE 인스턴스를 생성한다.</summary>
        protected abstract SynergyStatusEffect CreateSynergyStatusEffect();

        /// <summary>시너지가 없는 소환수에게 줄 효과를 걸고 돌려준다. 전체 효과가 없는 시너지는 null을 돌려준다.</summary>
        protected virtual StatusEffect ApplyToOther(Defender defender)
        {
            return null;
        }

        private StatusEffect ApplyToHolder(Defender defender)
        {
            SynergyStatusEffect effect = CreateSynergyStatusEffect();
            defender.StatusEffectController.Apply(effect, new SynergyStatusEffectContext(Activation, Definition, defender));
            return effect;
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
