using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Content.Battlefields;
using Tatica.Content.Summoners;

namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>전장 하나를 시작할 때 확정한 전장 정의와 편성. 전투 중에는 바뀌지 않는다.</summary>
    public sealed class BattleStart
    {
        public BattleStart(BattlefieldDefinition battlefield, IEnumerable<SummonerDefinition> summoners)
        {
            Battlefield = battlefield ?? throw new ArgumentNullException(nameof(battlefield));
            Summoners = Array.AsReadOnly(summoners?.ToArray() ?? throw new ArgumentNullException(nameof(summoners)));
        }

        public BattlefieldDefinition Battlefield { get; }

        /// <summary>출전한 소환술사. 순서가 배치 순서(위→아래)다.</summary>
        public IReadOnlyList<SummonerDefinition> Summoners { get; }
    }
}
