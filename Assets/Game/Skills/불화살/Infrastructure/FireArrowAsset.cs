using System.Collections.Generic;
using Tatica.Content.Skills;
using Tatica.Content.Skills.Infrastructure;
using Tatica.Skills.FireArrow.Domain;
using UnityEngine;

namespace Tatica.Skills.FireArrow.Infrastructure
{
    /// <summary>불화살 계열 스킬의 제작 원본.</summary>
    [CreateAssetMenu(menuName = "Skills/FireArrowAsset", fileName = "FireArrowAsset", order = 1)]
    public class FireArrowAsset : SkillAsset
    {
        protected override SkillDefinition CreateDefinition(
            int id, string displayName, float coolTimeSeconds, IReadOnlyDictionary<string, SkillCoefficient> coefficients)
        {
            return new FireArrowDefinition(id, displayName, coolTimeSeconds, coefficients);
        }
    }
}
