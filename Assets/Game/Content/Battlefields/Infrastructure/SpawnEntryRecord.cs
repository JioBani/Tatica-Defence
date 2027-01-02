using System;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Content.Battlefields.Infrastructure
{
    /// <summary>한 침략자 종류의 등장 수와 시각을 입력하는 항목.</summary>
    [Serializable]
    public class SpawnEntryRecord
    {
        [Tooltip("소환할 적 유닛")]
        public UnitLoadoutAsset aggressor;

        [Tooltip("소환 수")]
        [Min(1)] public int count = 1;

        [Tooltip("소환 시간")]
        public SerializableTime spawnTime;

        [Tooltip("침략자 성급 (1~3)")]
        [Range(1, 3)] public int star = 1;

        public SpawnDefinition CreateDefinition()
        {
            if (aggressor == null || aggressor.Unit == null)
            {
                throw new ArgumentException("침략자 출전 구성이나 그 유닛이 연결되지 않았다.");
            }
            return new SpawnDefinition(aggressor.Unit.CreateDefinition(), star, count, spawnTime.ToTimeSpan());
        }
    }
}
