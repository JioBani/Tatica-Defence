using System;

namespace Tatica.Content.Battlefields
{
    /// <summary>정규 라운드를 모두 이긴 뒤 끝없이 이어지는 엑스트라 구간. 회차별 난이도는 ExtraRoundDifficultyScaler가 계산한다.</summary>
    public sealed class ExtraRoundDefinition
    {
        /// <param name="isEnabled">꺼져 있으면 정규 라운드를 모두 이긴 즉시 전장이 끝난다.</param>
        /// <param name="baseRound">모든 엑스트라 회차가 쓰는 침략자 구성.</param>
        /// <param name="baseDifficultyPercent">첫 엑스트라 회차의 난이도 비율. 0이면 정규와 같은 강도에서 시작한다.</param>
        /// <param name="difficultyGrowthPerRound">회차마다 누적 능력치 배율에 곱하는 성장 계수.</param>
        public ExtraRoundDefinition(bool isEnabled, RoundDefinition baseRound, float baseDifficultyPercent, float difficultyGrowthPerRound)
        {
            IsEnabled = isEnabled;
            BaseRound = baseRound ?? throw new ArgumentNullException(nameof(baseRound));
            BaseDifficultyPercent = baseDifficultyPercent;
            DifficultyGrowthPerRound = difficultyGrowthPerRound;
        }

        public bool IsEnabled { get; }

        public RoundDefinition BaseRound { get; }

        public float BaseDifficultyPercent { get; }

        public float DifficultyGrowthPerRound { get; }
    }
}
