using System;
using Tatica.Content.Battlefields;

namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>전장 하나를 시작할 때 확정한 전장 정의와 편성. 전투 중에는 바뀌지 않는다.</summary>
    public sealed class BattleStart
    {
        public BattleStart(BattlefieldDefinition battlefield, BattleFormation formation)
        {
            Battlefield = battlefield ?? throw new ArgumentNullException(nameof(battlefield));
            Formation = formation ?? throw new ArgumentNullException(nameof(formation));
        }

        public BattlefieldDefinition Battlefield { get; }

        public BattleFormation Formation { get; }
    }
}
