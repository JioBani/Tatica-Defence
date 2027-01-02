using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Content.Summoners;

namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>
    /// 전장 하나에 출전하는 소환술사와 소환수 종류. 만든 뒤에는 바뀌지 않는다.
    /// 소환 후보, 시너지와 특성은 모두 이 편성에서 정하므로 같은 소환수가 두 소환술사에 속할 수 없다.
    /// </summary>
    public sealed class BattleFormation
    {
        /// <param name="summoners">배치 순서(위→아래)대로 넣은 출전 소환술사.</param>
        public BattleFormation(IEnumerable<SummonerDefinition> summoners)
        {
            SummonerDefinition[] formation = summoners?.ToArray() ?? throw new ArgumentNullException(nameof(summoners));
            if (formation.Length == 0)
            {
                throw new ArgumentException("편성에 소환술사가 없다.", nameof(summoners));
            }

            var summonerIds = new HashSet<int>();
            var ownersBySummon = new Dictionary<int, SummonerDefinition>();
            for (int i = 0; i < formation.Length; i++)
            {
                SummonerDefinition summoner = formation[i];
                if (summoner == null)
                {
                    throw new ArgumentException($"편성의 {i + 1}번째 소환술사가 비어 있다.", nameof(summoners));
                }
                if (!summonerIds.Add(summoner.Id))
                {
                    throw new ArgumentException($"편성에 소환술사 ID {summoner.Id}이 두 번 있다('{summoner.DisplayName}').", nameof(summoners));
                }
                if (summoner.SummonIds.Count == 0)
                {
                    throw new ArgumentException($"소환술사 '{summoner.DisplayName}'에게 소환수가 없다.", nameof(summoners));
                }

                foreach (int summonId in summoner.SummonIds)
                {
                    if (!ownersBySummon.TryAdd(summonId, summoner))
                    {
                        throw new ArgumentException(
                            $"소환수 ID {summonId}이 '{ownersBySummon[summonId].DisplayName}'과 '{summoner.DisplayName}'의 목록에 겹친다.",
                            nameof(summoners));
                    }
                }
            }

            Summoners = Array.AsReadOnly(formation);
            SummonIds = Array.AsReadOnly(ownersBySummon.Keys.OrderBy(id => id).ToArray());
        }

        /// <summary>출전한 소환술사. 순서가 배치 순서(위→아래)다.</summary>
        public IReadOnlyList<SummonerDefinition> Summoners { get; }

        /// <summary>
        /// 이번 전장에 나올 수 있는 모든 소환수의 UnitDefinition.Id. 소환술사의 배치 순서를 바꿔도
        /// 같은 난수에서 같은 소환 카드가 나오도록 ID 순으로 둔다.
        /// </summary>
        public IReadOnlyList<int> SummonIds { get; }
    }
}
