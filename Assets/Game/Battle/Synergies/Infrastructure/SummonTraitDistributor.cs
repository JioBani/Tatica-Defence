using System.Collections.Generic;
using Tatica.Content.Summoners;
using UnityEngine;

namespace Tatica.Battle.Synergies.Infrastructure
{
    /// <summary>소환수 풀 전체에 특성을 균등 랜덤으로 분배한다.</summary>
    public class SummonTraitDistributor
    {
        /// <summary>소환술사마다 소환수를 하나씩 골라 특성을 정한다.</summary>
        /// <param name="traitCount">분배할 특성 목록의 길이.</param>
        /// <returns>소환수 종류의 Id마다 특성 목록에서 고른 번호.</returns>
        public Dictionary<int, int> Distribute(IReadOnlyList<SummonerDefinition> summoners, int traitCount)
        {
            var result = new Dictionary<int, int>();
            if (traitCount == 0)
            {
                Debug.LogError("[SummonTraitDistributor] 특성 풀이 비어 있어 분배 불가");
            }
            else
            {
                foreach (SummonerDefinition summoner in summoners)
                {
                    if (summoner.SummonIds.Count == 0)
                    {
                        Debug.LogWarning($"[SummonTraitDistributor] 소환수 목록이 비어있는 소환술사 발견: {summoner.DisplayName}");
                    }

                    foreach (int summonId in summoner.SummonIds)
                    {
                        result[summonId] = Random.Range(0, traitCount);
                    }
                }
            }
            return result;
        }
    }
}
