using Common.Data.StatusEffects;
using Common.Data.Synergies;
using Common.Scripts.SceneSingleton;
using Scenes.Battle.Feature.Unit.Defenders;
using Tatica.Battle.Synergies.Infrastructure;
using UnityEngine;

namespace Scenes.Battle.Feature.Synergy
{
    /// <summary>등록된 시너지 동작에 씬 의존성을 넣어 만든다. 동작 목록은 BattleSynergies에 있다.</summary>
    public class SynergyControllerFactory : SceneSingleton<SynergyControllerFactory>
    {
        [SerializeField] private SummonedUnitRoster summonedUnitRoster;

        [Header("부수 SE 정의")]
        [Tooltip("비전 마법사 주문력 부수 효과의 SE 정의 데이터")]
        [SerializeField] private StatusEffectAsset arcanistSpellPowerDefinition;

        private SynergyRegistry _registry;

        // 다른 컴포넌트의 초기화가 먼저 실행되어도 쓸 수 있도록 처음 쓸 때 만든다.
        private SynergyRegistry Registry => _registry ??= new SynergyRegistry(BattleSynergies.Registrations);

        /// <summary>시너지의 동작 키에 등록된 컨트롤러를 만든다. 등록된 구현이 없으면 예외를 던진다.</summary>
        public SynergyController Create(SynergyActivation activation)
        {
            return Registry.Create(activation, new SynergyDependencies(summonedUnitRoster, arcanistSpellPowerDefinition));
        }

        /// <summary>시너지를 쓸 수 있는지 전장을 시작할 때 확인한다. 아니면 Create와 같은 예외를 던진다.</summary>
        public void Validate(SynergyAsset synergy)
        {
            Registry.Validate(synergy.CreateDefinition());
        }
    }
}
