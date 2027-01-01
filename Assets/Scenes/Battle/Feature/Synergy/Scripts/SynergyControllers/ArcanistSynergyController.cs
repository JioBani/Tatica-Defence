using Common.Data.StatusEffects;
using Common.Scripts.StatusEffect;
using Scenes.Battle.Feature.Synergy.SynergyEffects;
using Scenes.Battle.Feature.Unit.Defenders;

namespace Scenes.Battle.Feature.Synergy.SynergyControllers
{
    /// <summary>
    /// 비전 마법사 시너지 컨트롤러.
    /// 시너지 보유 유닛에는 ArcanistSSE를, 비보유 유닛에는 ArcanistSpellPowerEffect를 부여한다.
    /// </summary>
    public class ArcanistSynergyController : SynergyController
    {
        private readonly StatusEffectAsset _spellPowerEffectDefinition;

        public ArcanistSynergyController(
            SynergyActivation activation,
            StatusEffectAsset spellPowerEffectDefinition)
            : base(activation)
        {
            _spellPowerEffectDefinition = spellPowerEffectDefinition;
        }

        /// <summary>ArcanistSynergyStatusEffect 인스턴스를 생성한다.</summary>
        protected override SynergyStatusEffect CreateSynergyStatusEffect()
        {
            return new ArcanistSynergyStatusEffect(Definition.StatusEffectDefinition);
        }

        /// <summary>비보유 유닛에 낮은 주문력 효과를 건다. 시너지가 켜질 때 이미 전장에 있던 유닛도 받는다.</summary>
        protected override StatusEffect ApplyToOther(Defender defender)
        {
            var effect = new ArcanistSpellPowerEffect(_spellPowerEffectDefinition);
            defender.StatusEffectController.Apply(effect, new TierLinkedStatusEffectContext(Activation, Definition, defender));
            return effect;
        }
    }
}
