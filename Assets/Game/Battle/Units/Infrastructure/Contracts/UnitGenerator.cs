using System;
using System.Collections.Generic;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Summoners.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Units.Infrastructure.Contracts
{
    /// <summary>유닛을 풀에서 꺼내 생성 번호를 매기고 초기화한다.</summary>
    public class UnitGenerator : MonoBehaviour
    {
        [SerializeField] private GameObject summonedUnitPrefab;
        [SerializeField] private GameObject invaderPrefab;
        [SerializeField] private GameObject summonerPrefab;

        [SerializeField] private Transform enemyField;

        [Header("씬 의존성")]
        [SerializeField] private ObjectPooler objectPooler;

        private ISkillFactory _skillFactory;
        private long _lastSpawnNumber;

        /// <summary>이 생성기가 꺼낸 유닛을 생성 번호로 찾는 곳.</summary>
        public SpawnedUnits SpawnedUnits { get; } = new SpawnedUnits();

        /// <summary>전장을 조립할 때 첫 스폰보다 먼저 한 번 부른다.</summary>
        public void SetDependencies(ISkillFactory skillFactory)
        {
            _skillFactory = skillFactory ?? throw new ArgumentNullException(nameof(skillFactory));
        }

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
                    _skillFactory.Validate(loadout.Skill.CreateDefinition());
                }
            }
        }

        /// <param name="star">초기 성급.</param>
        public Unit GenerateSummonedUnit(UnitLoadoutAsset data, int star = 1)
        {
            return Generate(data, summonedUnitPrefab, star);
        }

        /// <param name="star">침략자 성급. SpawnEntry에서 전달받는다.</param>
        public Unit GenerateInvader(UnitLoadoutAsset data, int star = 1)
        {
            return Generate(data, invaderPrefab, star);
        }

        public Unit GenerateSummoner(SummonerLoadoutAsset data)
        {
            return Generate(data, summonerPrefab);
        }

        public void RemoveUnit(Unit unit)
        {
            objectPooler.DeSpawn(unit.GetComponent<Poolable>());
        }

        private Unit Generate(UnitLoadoutAsset data, GameObject prefab, int star = 1)
        {
            GameObject newUnit = objectPooler.Spawn(prefab, enemyField);
            try
            {
                return Initialize(newUnit.GetComponent<Unit>(), data, star);
            }
            catch
            {
                // 초기화를 마치지 못한 유닛이 전장에 남지 않게 한다.
                objectPooler.DeSpawn(newUnit.GetComponent<Poolable>());
                throw;
            }
        }

        private Unit Initialize(Unit unit, UnitLoadoutAsset data, int star)
        {
            _lastSpawnNumber++;
            var spawnId = new UnitSpawnId(_lastSpawnNumber);
            SpawnedUnits.Add(spawnId, unit);
            unit.SetSpawn(spawnId, data, star);
            return unit;
        }
    }
}
