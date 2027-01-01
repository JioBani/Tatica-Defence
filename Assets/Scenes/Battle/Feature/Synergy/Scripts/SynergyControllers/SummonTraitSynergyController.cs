namespace Scenes.Battle.Feature.Synergy.SynergyControllers
{
    /// <summary>
    /// 소환수 특성 8종이 함께 쓰는 동작. 아직 효과 수치가 정해지지 않아 수와 티어만 보여 주고 빈 SE를 건다.
    /// 특성에 실제 효과가 생기면 전용 컨트롤러를 만들어 새 동작 키로 등록하고 그 특성 에셋의 키를 바꾼다.
    /// </summary>
    public class SummonTraitSynergyController : SynergyController
    {
        public SummonTraitSynergyController(SynergyActivation activation) : base(activation) { }

        /// <summary>효과가 없는 SE를 생성한다.</summary>
        protected override SynergyStatusEffect CreateSynergyStatusEffect()
        {
            return new NoOpSynergyStatusEffect(Definition.StatusEffectDefinition);
        }
    }
}
