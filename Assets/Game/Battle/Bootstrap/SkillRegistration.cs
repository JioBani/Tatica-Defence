using System;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Content.Skills;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>스킬 동작 하나의 등록 정보. 씬이나 스킬 객체를 만들지 않고도 어떤 구현인지 읽을 수 있다.</summary>
    public sealed class SkillRegistration
    {
        private readonly Func<SkillDefinition, ISkill> _createSkill;
        private readonly Func<SkillDefinition, ISkillMessageView, ISkillPresentation> _createPresentation;

        private SkillRegistration(
            string behaviorId, Type definitionType, Type skillType,
            Func<SkillDefinition, ISkill> createSkill,
            Func<SkillDefinition, ISkillMessageView, ISkillPresentation> createPresentation)
        {
            BehaviorId = behaviorId;
            DefinitionType = definitionType;
            SkillType = skillType;
            _createSkill = createSkill;
            _createPresentation = createPresentation;
        }

        public string BehaviorId { get; }

        /// <summary>이 동작이 읽는 설정 형식.</summary>
        public Type DefinitionType { get; }

        /// <summary>실행 구현 형식.</summary>
        public Type SkillType { get; }

        public static SkillRegistration Create<TDefinition, TSkill>(
            string behaviorId, Func<TDefinition, TSkill> createSkill,
            Func<TDefinition, ISkillMessageView, ISkillPresentation> createPresentation)
            where TDefinition : SkillDefinition
            where TSkill : class, ISkill
        {
            if (string.IsNullOrWhiteSpace(behaviorId))
            {
                throw new ArgumentException($"{typeof(TSkill).FullName}의 동작 키가 비어 있다.", nameof(behaviorId));
            }
            if (createSkill == null)
            {
                throw new ArgumentNullException(nameof(createSkill), $"스킬 동작 '{behaviorId}'의 생성 함수가 없다.");
            }
            if (createPresentation == null)
            {
                throw new ArgumentNullException(nameof(createPresentation), $"스킬 동작 '{behaviorId}'의 연출 생성 함수가 없다.");
            }

            return new SkillRegistration(
                behaviorId, typeof(TDefinition), typeof(TSkill),
                definition => createSkill((TDefinition)definition),
                (definition, messageView) => createPresentation((TDefinition)definition, messageView));
        }

        /// <summary>정의 형식은 SkillRegistry가 먼저 확인한다.</summary>
        internal ISkill CreateSkill(SkillDefinition definition)
        {
            return _createSkill(definition);
        }

        internal ISkillPresentation CreatePresentation(SkillDefinition definition, ISkillMessageView messageView)
        {
            return _createPresentation(definition, messageView);
        }
    }
}
