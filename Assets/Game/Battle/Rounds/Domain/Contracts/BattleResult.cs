namespace Tatica.Battle.Rounds.Domain.Contracts
{
    /// <summary>전장이 끝난 순간에 확정한 승패와 기록. 화면을 다시 열어도 같은 값을 읽는다.</summary>
    public sealed class BattleResult
    {
        private BattleResult(bool isVictory, int roundNumber, int clearedRoundCount, int extraOrdinal, BattleReward? reward)
        {
            IsVictory = isVictory;
            RoundNumber = roundNumber;
            ClearedRoundCount = clearedRoundCount;
            ExtraOrdinal = extraOrdinal;
            Reward = reward;
        }

        public bool IsVictory { get; }

        /// <summary>마지막으로 도달한 회차. 이기지 못한 회차도 포함한다.</summary>
        public int RoundNumber { get; }

        /// <summary>실제로 이긴 회차 수.</summary>
        public int ClearedRoundCount { get; }

        /// <summary>도달한 엑스트라의 0부터 시작하는 순번. 정규 회차에서 끝났으면 -1이다.</summary>
        public int ExtraOrdinal { get; }

        /// <summary>임무 완수로 확정한 기본 보상. 승리하면 항상 있고 패배하면 없다. 승패는 IsVictory로 판단한다.</summary>
        public BattleReward? Reward { get; }

        public static BattleResult Win(int roundNumber, int clearedRoundCount, int extraOrdinal, BattleReward reward)
        {
            return new BattleResult(true, roundNumber, clearedRoundCount, extraOrdinal, reward);
        }

        public static BattleResult Lose(int roundNumber, int clearedRoundCount)
        {
            return new BattleResult(false, roundNumber, clearedRoundCount, -1, null);
        }
    }
}
