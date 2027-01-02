using Scenes.Battle.Feature.Unit.SummonedUnits;
using Scenes.Battle.Feature.Units;
using Tatica.Battle.Bootstrap;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Scenes.Battle.Feature.Synergy
{
    /// <summary>등록된 시너지 동작을 이 씬의 유닛과 소환수 명단에 연결한다. 동작 목록은 BattleSynergies에 있다.</summary>
    public class SynergyControllerFactory : SceneSingleton<SynergyControllerFactory>
    {
        [SerializeField] private SummonedUnitRoster summonedUnitRoster;

        [Tooltip("효과가 가리킨 유닛을 찾을 때 쓰는 생성기")]
        [SerializeField] private UnitGenerator unitGenerator;

        private SynergyRegistry _registry;

        // 다른 컴포넌트의 초기화가 먼저 실행되어도 쓸 수 있도록 처음 쓸 때 만든다.
        private SynergyRegistry Registry => _registry ??= new SynergyRegistry(BattleSynergies.Registrations);

        /// <summary>시너지의 동작 키에 등록된 구현으로 컨트롤러를 만든다. 등록된 구현이 없으면 예외를 던진다.</summary>
        public SynergyController Create(SynergyActivation activation)
        {
            return new SynergyController(
                activation, Registry.Create(activation.Definition.CreateDefinition()),
                unitGenerator.SpawnedUnits, summonedUnitRoster);
        }

        /// <summary>시너지를 쓸 수 있는지 전장을 시작할 때 확인한다. 아니면 Create와 같은 예외를 던진다.</summary>
        public void Validate(SynergyAsset synergy)
        {
            Registry.Validate(synergy.CreateDefinition());
        }
    }
}
