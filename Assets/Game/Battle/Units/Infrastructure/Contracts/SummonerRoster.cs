using System.Collections.Generic;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Content.Summoners;
using Tatica.Content.Summoners.Infrastructure;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Units.Infrastructure.Contracts
{
    /// <summary>소환술사의 생성·배치·정리를 관리한다.</summary>
    public class SummonerRoster : SceneSingleton<SummonerRoster>
    {
        [SerializeField] private BattleEntry battleEntry;
        [SerializeField] private UnitGenerator unitGenerator;
        [SerializeField] private List<Transform> spawnPoints;

        private readonly List<Summoner> _summoners = new();

        /// <summary>이번 전장의 편성. 순서가 배치 순서(위→아래)다.</summary>
        public IReadOnlyList<SummonerDefinition> Formation => battleEntry.BattleStart.Summoners;

        /// <summary>편성한 소환술사의 출전 구성. 순서는 Formation과 같다.</summary>
        public IReadOnlyList<SummonerLoadoutAsset> Summoners => battleEntry.SummonerLoadouts;

        /// <summary>스폰된 소환술사 인스턴스 목록(QA 관측용 read-only).</summary>
        public IReadOnlyList<Summoner> SpawnedSummoners => _summoners;

        private void Start()
        {
            SpawnSummoners();
        }

        // ── 스폰 ──

        /// <summary>편성 순서대로 소환술사를 스폰 포인트에 배치한다.</summary>
        private void SpawnSummoners()
        {
            if (Formation.Count == 0)
            {
                Debug.LogError("[SummonerRoster] 편성에 소환술사가 없습니다. BattleEntry의 편성을 확인하세요.");
            }

            for (int i = 0; i < Formation.Count && i < spawnPoints.Count; i++)
            {
                Unit unit = unitGenerator.GenerateSummoner(Summoners[i]);

                unit.transform.position = new Vector3(
                    spawnPoints[i].position.x,
                    spawnPoints[i].position.y,
                    unit.transform.position.z
                );

                Summoner summoner = unit.GetComponent<Summoner>();
                _summoners.Add(summoner);
            }
        }
    }
}
