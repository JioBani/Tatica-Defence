using System.Collections.Generic;
using Tatica.Content.Skills;

namespace Tatica.Skills.FireArrow.Domain
{
    /// <summary>불화살의 설정. 피해 계수가 반드시 있어야 한다.</summary>
    public sealed class FireArrowDefinition : SkillDefinition
    {
        public const string FireArrowBehaviorId = "FireArrow";

        private const string DamageKey = "damage";

        public FireArrowDefinition(
            int id, string displayName, float coolTimeSeconds, IReadOnlyDictionary<string, SkillCoefficient> coefficients)
            : base(id, displayName, coolTimeSeconds, coefficients)
        {
            Damage = GetCoefficient(DamageKey);
        }

        public override string BehaviorId => FireArrowBehaviorId;

        /// <summary>치명타와 방어를 적용하기 전의 기초 피해.</summary>
        public SkillCoefficient Damage { get; }
    }
}
