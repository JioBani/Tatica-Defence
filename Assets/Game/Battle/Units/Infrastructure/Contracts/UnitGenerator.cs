using System;
using System.Collections.Generic;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Battle.Skills.Infrastructure.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Summoners.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Units.Infrastructure.Contracts
{
    public class UnitGenerator : MonoBehaviour
    {
        [SerializeField] private GameObject summonedUnitPrefab;
        [SerializeField] private GameObject invaderPrefab;
        [SerializeField] private GameObject summonerPrefab;

        [SerializeField] private Transform enemyField;

        [Header("씬 의존성")]
        [SerializeField] private ObjectPooler objectPooler;
        [SerializeField] private TimerScheduler timerScheduler;
        [Tooltip("ISkillFactory를 구현한 컴포넌트")]
        [SerializeField] private MonoBehaviour skillFactory;
        [Tooltip("IEffectReactionQueueFactory를 구현한 컴포넌트")]
        [SerializeField] private MonoBehaviour reactionQueueFactory;
        [SerializeField] private RoundCoordinator roundCoordinator;

        private IEffectReactionQueue _reactions;
        private long _lastSpawnNumber;

        private ISkillFactory SkillFactory => skillFactory as ISkillFactory
            ?? throw new InvalidOperationException($"'{name}'의 skillFactory에 ISkillFactory 컴포넌트가 연결되지 않았다.");

        // 한 유닛의 효과가 일으킨 사건에 다른 유닛의 효과가 이어서 반응할 수 있어 모든 유닛이 대기열 하나를 쓴다.
        private IEffectReactionQueue Reactions => _reactions ??= CreateReactions();

        /// <summary>이 생성기가 꺼낸 유닛을 생성 번호로 찾는 곳.</summary>
        public SpawnedUnits SpawnedUnits { get; } = new SpawnedUnits();

        /// <summary>스폰할 수 있는 유닛의 스킬 설정과 실행 구현을 미리 확인한다. 잘못된 스킬이 있으면 예외를 던진다.</summary>
        public void ValidateSkills(IReadOnlyList<UnitLoadoutAsset> loadouts)
        {
            for (int i = 0; i < loadouts.Count; i++)
            {
                UnitLoadoutAsset loadout = loadouts[i];
                if (loadout == null)
                {
                    throw new InvalidOperationException($"스폰할 유닛 목록의 {i}번 칸이 비어 있다.");
                }

                // 스킬이 없는 유닛은 정상이다.
                if (loadout.Skill != null)
                {
                    SkillFactory.Validate(loadout.Skill.CreateDefinition());
                }
            }
        }

        private Unit Generate(UnitLoadoutAsset data, GameObject prefab, int star = 1)
        {
            GameObject newUnit = objectPooler.Spawn(
                prefab,
                enemyField
            );

            try
            {
                return Initialize(newUnit, data, star);
            }
            catch
            {
                // 초기화를 마치지 못한 유닛이 전장에 남지 않게 한다.
                objectPooler.DeSpawn(newUnit.GetComponent<Poolable>());
                throw;
            }
        }

        private Unit Initialize(GameObject newUnit, UnitLoadoutAsset data, int star)
        {
            var unitComponent = newUnit.GetComponent<Unit>();

            // SetSpawn이 스킬을 만들므로 그 전에 전달한다. 침략자처럼 스킬을 쓰지 않는 유닛도 있다.
            if (newUnit.TryGetComponent(out ISkillDependencyReceiver skillReceiver))
            {
                skillReceiver.SetDependencies(timerScheduler, SkillFactory);
            }

            foreach (IEffectReactionReceiver receiver in newUnit.GetComponentsInChildren<IEffectReactionReceiver>(true))
            {
                receiver.SetDependencies(Reactions);
            }

            _lastSpawnNumber++;
            var spawnId = new UnitSpawnId(_lastSpawnNumber);
            SpawnedUnits.Add(spawnId, unitComponent);
            unitComponent.SetSpawn(spawnId, data, star);

            return unitComponent;
        }

        private IEffectReactionQueue CreateReactions()
        {
            IEffectReactionQueueFactory factory = reactionQueueFactory as IEffectReactionQueueFactory
                ?? throw new InvalidOperationException(
                    $"'{name}'의 reactionQueueFactory에 IEffectReactionQueueFactory 컴포넌트가 연결되지 않았다.");
            return factory.Create(roundCoordinator.Rounds);
        }

        /// <summary>
        /// 소환수 프리팹을 스폰하고 초기화한다.
        /// </summary>
        /// <param name="data">유닛 설정 데이터.</param>
        /// <param name="star">초기 성급.</param>
        public Unit GenerateSummonedUnit(UnitLoadoutAsset data, int star = 1)
        {
            return Generate(data, summonedUnitPrefab, star);
        }
        
        /// <summary>
        /// 침략자 프리팹을 스폰하고 초기화한다.
        /// </summary>
        /// <param name="data">유닛 설정 데이터.</param>
        /// <param name="star">침략자 성급. SpawnEntry에서 전달받는다.</param>
        public Unit GenerateInvader(UnitLoadoutAsset data, int star = 1)
        {
            return Generate(data, invaderPrefab, star);
        }

        /// <summary>소환술사 프리팹을 스폰하고 초기화한다.</summary>
        public Unit GenerateSummoner(SummonerLoadoutAsset data)
        {
            return Generate(data, summonerPrefab);
        }

        public void RemoveUnit(Unit unit)
        {
            objectPooler.DeSpawn(unit.GetComponent<Poolable>());
        }
    }
}
