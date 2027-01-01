using System;
using System.Collections.Generic;
using Scenes.Battle.Feature.Synergy;
using Tatica.Content.Synergies;

namespace Tatica.Battle.Synergies.Infrastructure
{
    /// <summary>등록된 시너지 동작을 키로 찾아 만든다. 맞는 구현이 없으면 대신할 동작 없이 실패한다.</summary>
    public sealed class SynergyRegistry
    {
        private readonly Dictionary<string, SynergyRegistration> _registrations = new();

        /// <summary>같은 동작 키를 두 번 등록하면 예외를 던진다.</summary>
        public SynergyRegistry(IEnumerable<SynergyRegistration> registrations)
        {
            if (registrations == null)
            {
                throw new ArgumentNullException(nameof(registrations));
            }

            foreach (SynergyRegistration registration in registrations)
            {
                if (_registrations.TryGetValue(registration.BehaviorId, out SynergyRegistration existing))
                {
                    throw new ArgumentException(
                        $"시너지 동작 키 '{registration.BehaviorId}'를 {existing.ControllerType.FullName}와 {registration.ControllerType.FullName}가 함께 등록했다.",
                        nameof(registrations));
                }
                _registrations.Add(registration.BehaviorId, registration);
            }
        }

        public SynergyController Create(SynergyActivation activation, SynergyDependencies dependencies)
        {
            if (activation == null)
            {
                throw new ArgumentNullException(nameof(activation));
            }

            return GetRegistration(activation.Definition.CreateDefinition()).CreateController(activation, dependencies);
        }

        /// <summary>정의에 맞는 구현이 등록됐는지 시작할 때 미리 확인한다. 아니면 Create와 같은 예외를 던진다. 동작은 만들지 않는다.</summary>
        public void Validate(SynergyDefinition definition)
        {
            GetRegistration(definition);
        }

        private SynergyRegistration GetRegistration(SynergyDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            string synergy = $"시너지 '{definition.DisplayName}'(ID {definition.Id})";
            if (string.IsNullOrWhiteSpace(definition.BehaviorId))
            {
                throw new InvalidOperationException($"{synergy}의 동작 키가 비어 있다.");
            }
            if (!_registrations.TryGetValue(definition.BehaviorId, out SynergyRegistration registration))
            {
                throw new InvalidOperationException($"{synergy}의 동작 키 '{definition.BehaviorId}'에 등록된 구현이 없다.");
            }
            return registration;
        }
    }
}
