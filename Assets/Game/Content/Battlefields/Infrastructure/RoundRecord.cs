using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Tatica.Content.Battlefields.Infrastructure
{
    /// <summary>한 라운드의 침략자 구성을 입력하는 항목.</summary>
    [Serializable]
    public class RoundRecord
    {
        [Tooltip("라운드 순서. 실제 진행은 목록 순서를 따른다.")]
        public int roundIndex;

        [Tooltip("스폰 정보 목록")]
        public List<SpawnEntryRecord> spawnEntries = new List<SpawnEntryRecord>();

        public RoundDefinition CreateDefinition()
        {
            if (spawnEntries == null)
            {
                throw new ArgumentException("스폰 목록이 없다.");
            }
            return new RoundDefinition(spawnEntries.Select(CreateSpawn));
        }

        private static SpawnDefinition CreateSpawn(SpawnEntryRecord entry, int index)
        {
            try
            {
                return entry.CreateDefinition();
            }
            catch (ArgumentException error)
            {
                throw new ArgumentException($"{index + 1}번째 스폰 항목: {error.Message}", error);
            }
        }
    }
}
