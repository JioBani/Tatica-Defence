using System;
using System.Collections.Generic;
using Common.Data.Summoners.SummonerLoadOuts;
using Common.Data.Units.UnitLoadOuts;
using Common.Scripts.ObjectPool;
using Common.Scripts.Timers;
using Scenes.Battle.Feature.Rounds;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Effects.Application;
using Tatica.Battle.Effects.Infrastructure;
using Tatica.Battle.Skills.Infrastructure;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using UnityEngine;

namespace Scenes.Battle.Feature.Units
{
    public class UnitGenerator : MonoBehaviour
    {
        [SerializeField] private GameObject unitPrefab;
        [SerializeField] private GameObject defenderPrefab;
        [SerializeField] private GameObject aggressorPrefab;
        [SerializeField] private GameObject aggressorSamplePrefab;
        [SerializeField] private GameObject summonerPrefab;
        
        [SerializeField] private Transform enemyField;

        [Header("씬 의존성")]
        [SerializeField] private ObjectPooler objectPooler;
        [SerializeField] private TimerScheduler timerScheduler;
        [SerializeField] private SkillFactory skillFactory;
        [SerializeField] private RoundCoordinator roundCoordinator;

        private EffectReactionQueue _reactions;
        private long _lastSpawnNumber;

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
                    skillFactory.Validate(loadout.Skill.CreateDefinition());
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

            // SetSpawn이 스킬을 만들므로 그 전에 전달한다. 침략자처럼 SkillCaster가 없는 유닛도 있다.
            if (newUnit.TryGetComponent(out SkillCaster skillCaster))
            {
                skillCaster.SetDependencies(timerScheduler, skillFactory);
            }

            // 한 유닛의 효과가 일으킨 사건에 다른 유닛의 효과가 이어서 반응할 수 있어 모든 유닛이 대기열 하나를 쓴다.
            _reactions ??= new EffectReactionQueue(() => roundCoordinator.CurrentBattle);
            foreach (EffectHookBinder binder in newUnit.GetComponentsInChildren<EffectHookBinder>(true))
            {
                binder.SetDependencies(_reactions);
            }

            _lastSpawnNumber++;
            var spawnId = new UnitSpawnId(_lastSpawnNumber);
            SpawnedUnits.Add(spawnId, unitComponent);
            unitComponent.SetSpawn(spawnId, data, star);

            return unitComponent;
        }

        /// <summary>
        /// 소환수(디펜더) 프리팹을 스폰하고 초기화한다.
        /// </summary>
        /// <param name="data">유닛 설정 데이터.</param>
        /// <param name="star">초기 성급.</param>
        public Unit GenerateDefender(UnitLoadoutAsset data, int star = 1)
        {
            return Generate(data, defenderPrefab, star);
        }
        
        /// <summary>
        /// 침략자 프리팹을 스폰하고 초기화한다.
        /// </summary>
        /// <param name="data">유닛 설정 데이터.</param>
        /// <param name="star">침략자 성급. SpawnEntry에서 전달받는다.</param>
        public Unit GenerateAggressor(UnitLoadoutAsset data, int star = 1)
        {
            return Generate(data, aggressorPrefab, star);
        }

        /// <summary>소환술사 프리팹을 스폰하고 초기화한다.</summary>
        public Unit GenerateSummoner(SummonerLoadoutAsset data)
        {
            return Generate(data, summonerPrefab);
        }

        public Unit GenerateAggressorSample(UnitLoadoutAsset data)
        {
            return Generate(data, aggressorSamplePrefab);
        }

        public void RemoveUnit(Unit unit)
        {
            objectPooler.DeSpawn(unit.GetComponent<Poolable>());
        }
    }
}
