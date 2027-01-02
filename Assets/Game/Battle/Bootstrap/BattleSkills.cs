using System.Collections.Generic;
using Tatica.Skills.FireArrow.Application;
using Tatica.Skills.FireArrow.Domain;
using Tatica.Skills.FireArrow.Presentation;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>
    /// 전장에서 쓰는 스킬 동작의 등록 목록. 전장과 누락 검사가 같은 목록을 읽는다.
    /// 새 동작은 여기에 한 항목을 더하고, 수치만 다른 스킬은 에셋만 추가한다.
    /// </summary>
    public static class BattleSkills
    {
        public static IReadOnlyList<SkillRegistration> Registrations { get; } = new[]
        {
            SkillRegistration.Create<FireArrowDefinition, FireArrowSkill>(
                FireArrowDefinition.FireArrowBehaviorId,
                definition => new FireArrowSkill(definition),
                (definition, messageView) => new FireArrowPresentation(definition, messageView)),
        };
    }
}
