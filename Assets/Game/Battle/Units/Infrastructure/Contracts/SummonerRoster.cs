using System;
using System.Collections.Generic;
using Tatica.Content.Summoners.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Units.Infrastructure.Contracts
{
    /// <summary>소환술사의 생성·배치·정리를 관리한다.</summary>
    public class SummonerRoster : MonoBehaviour
    {
        [SerializeField] private UnitGenerator unitGenerator;
        [SerializeField] private List<Transform> spawnPoints;

        private readonly List<Summoner> _summoners = new();

        /// <summary>스폰된 소환술사 인스턴스 목록(QA 관측용 read-only).</summary>
        public IReadOnlyList<Summoner> SpawnedSummoners => _summoners;

        /// <summary>편성 순서대로 소환술사를 스폰 포인트에 배치한다. 첫 정비보다 먼저 한 번 부른다.</summary>
        public void SpawnSummoners(IReadOnlyList<SummonerLoadoutAsset> formation)
        {
            if (formation.Count > spawnPoints.Count)
            {
                // 자리가 없는 소환술사만 빼면 그 소환수와 시너지는 전장에 남는다.
                throw new InvalidOperationException(
                    $"[SummonerRoster] 편성은 {formation.Count}명인데 소환술사 자리는 {spawnPoints.Count}개다.");
            }

            for (int i = 0; i < formation.Count; i++)
            {
                Unit unit = unitGenerator.GenerateSummoner(formation[i]);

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
