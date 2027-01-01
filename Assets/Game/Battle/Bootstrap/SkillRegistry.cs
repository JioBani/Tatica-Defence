using System;
using System.Collections.Generic;
using Tatica.Battle.Skills.Application;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Content.Skills;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>등록된 스킬 동작을 키로 찾아 시전 절차를 만든다. 맞는 구현이 없으면 대신할 동작 없이 실패한다.</summary>
    public sealed class SkillRegistry : ISkillFactory
    {
        private readonly Dictionary<string, SkillRegistration> _registrations = new Dictionary<string, SkillRegistration>();

        /// <summary>같은 동작 키를 두 번 등록하면 예외를 던진다.</summary>
        public SkillRegistry(IEnumerable<SkillRegistration> registrations)
        {
            if (registrations == null)
            {
                throw new ArgumentNullException(nameof(registrations));
            }

            foreach (SkillRegistration registration in registrations)
            {
                if (_registrations.TryGetValue(registration.BehaviorId, out SkillRegistration existing))
                {
                    throw new ArgumentException(
                        $"스킬 동작 키 '{registration.BehaviorId}'를 {existing.SkillType.FullName}와 {registration.SkillType.FullName}가 함께 등록했다.",
                        nameof(registrations));
                }
                _registrations.Add(registration.BehaviorId, registration);
            }
        }

        public ISkillCasting Create(SkillDefinition definition, ISkillHost host)
        {
            SkillRegistration registration = GetRegistration(definition);
            return new SkillCasting(
                registration.CreateSkill(definition), registration.CreatePresentation(definition, host), host);
        }

        /// <summary>정의에 맞는 구현이 등록됐는지 시작할 때 미리 확인한다. 아니면 Create와 같은 예외를 던진다. 스킬은 만들지 않는다.</summary>
        public void Validate(SkillDefinition definition)
        {
            GetRegistration(definition);
        }

        private SkillRegistration GetRegistration(SkillDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            string skill = $"스킬 '{definition.DisplayName}'(ID {definition.Id})";
            string behaviorId = definition.BehaviorId;
            if (string.IsNullOrWhiteSpace(behaviorId))
            {
                throw new InvalidOperationException($"{skill}의 동작 키가 비어 있다.");
            }
            if (!_registrations.TryGetValue(behaviorId, out SkillRegistration registration))
            {
                throw new InvalidOperationException($"{skill}의 동작 키 '{behaviorId}'에 등록된 구현이 없다.");
            }
            if (!registration.DefinitionType.IsInstanceOfType(definition))
            {
                throw new InvalidOperationException(
                    $"{skill}의 동작 키 '{behaviorId}'는 {registration.DefinitionType.FullName} 설정이 필요한데 {definition.GetType().FullName}이 왔다.");
            }
            return registration;
        }
    }
}
