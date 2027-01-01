using System;
using Scenes.Battle.Feature.Synergy;

namespace Tatica.Battle.Synergies.Infrastructure
{
    /// <summary>시너지 동작 하나의 키, 구현 타입과 생성 함수. 키와 타입은 동작을 만들지 않고도 읽을 수 있다.</summary>
    public sealed class SynergyRegistration
    {
        private readonly Func<SynergyActivation, SynergyDependencies, SynergyController> _create;

        private SynergyRegistration(
            string behaviorId, Type controllerType, Func<SynergyActivation, SynergyDependencies, SynergyController> create)
        {
            BehaviorId = behaviorId;
            ControllerType = controllerType;
            _create = create;
        }

        public string BehaviorId { get; }

        public Type ControllerType { get; }

        public static SynergyRegistration Create<TController>(
            string behaviorId, Func<SynergyActivation, SynergyDependencies, TController> create)
            where TController : SynergyController
        {
            if (string.IsNullOrWhiteSpace(behaviorId))
            {
                throw new ArgumentException($"{typeof(TController).FullName}의 동작 키가 비어 있다.", nameof(behaviorId));
            }
            if (create == null)
            {
                throw new ArgumentNullException(nameof(create), $"시너지 동작 '{behaviorId}'의 생성 함수가 없다.");
            }

            return new SynergyRegistration(behaviorId, typeof(TController), create);
        }

        public SynergyController CreateController(SynergyActivation activation, SynergyDependencies dependencies)
        {
            return _create(activation, dependencies);
        }
    }
}
