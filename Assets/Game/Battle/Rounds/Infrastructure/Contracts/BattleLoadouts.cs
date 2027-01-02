using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Content.Summoners.Infrastructure;
using Tatica.Content.Units.Infrastructure;

namespace Tatica.Battle.Rounds.Infrastructure.Contracts
{
    /// <summary>
    /// 출전 에셋으로 편성을 만들고, 편성의 소환술사와 소환수를 프리팹·이미지·스킬이 담긴 에셋에 잇는다.
    /// 편성과 에셋이 같은 목록에서 나오므로 서로 다른 편성을 섞어 쓸 수 없다.
    /// </summary>
    public sealed class BattleLoadouts
    {
        private readonly Dictionary<int, UnitLoadoutAsset> _summons;

        /// <param name="summoners">배치 순서(위→아래)대로 넣은 출전 소환술사. 편성 규칙에 어긋나면 BattleFormation이 예외를 던진다.</param>
        public BattleLoadouts(IEnumerable<SummonerLoadoutAsset> summoners)
        {
            SummonerLoadoutAsset[] loadouts = summoners.ToArray();
            Formation = new BattleFormation(loadouts.Select(loadout => loadout.Summoner.CreateDefinition()));
            _summons = loadouts.SelectMany(loadout => loadout.Summoner.SummonPool).ToDictionary(loadout => loadout.Unit.ID);
            Summoners = Array.AsReadOnly(loadouts);
            Summons = Array.AsReadOnly(Formation.SummonIds.Select(GetSummon).ToArray());
        }

        /// <summary>이 에셋들로 만든 편성.</summary>
        public BattleFormation Formation { get; }

        /// <summary>소환술사의 출전 구성. 순서는 Formation.Summoners와 같다.</summary>
        public IReadOnlyList<SummonerLoadoutAsset> Summoners { get; }

        /// <summary>모든 소환수의 출전 구성. 순서는 Formation.SummonIds와 같다.</summary>
        public IReadOnlyList<UnitLoadoutAsset> Summons { get; }

        /// <summary>소환수 종류에 해당하는 출전 구성. 편성에 없는 종류면 예외를 던진다.</summary>
        public UnitLoadoutAsset GetSummon(int unitDefinitionId)
        {
            return _summons[unitDefinitionId];
        }
    }
}
