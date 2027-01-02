using System;
using UnityEngine;

namespace Tatica.Content.Battlefields.Infrastructure
{
    /// <summary>정규 클리어 뒤 이어지는 엑스트라 라운드를 입력하는 항목.</summary>
    [Serializable]
    public class ExtraRoundRecord
    {
        [Tooltip("엑스트라 라운드 활성 여부. 비활성 전장은 정규 클리어 후 즉시 종료된다.")]
        public bool enabled;

        [Tooltip("엑스트라 각 회차가 스폰할 기본 라운드 구성")]
        public RoundRecord baseRound = new RoundRecord();

        [Tooltip("엑스트라 첫 회차의 기본 난이도 비율 (0 = 정규와 동일, 0.5 = +50%)")]
        [Min(0f)] public float baseDifficultyPercent = 0f;

        [Tooltip("엑스트라 회차당 난이도 성장 계수 (1 초과, 클수록 가파름. 예: 1.5 = 매 회차 1.5배)")]
        [Min(1f)] public float difficultyGrowthPerRound = 1.5f;

        public ExtraRoundDefinition CreateDefinition()
        {
            return new ExtraRoundDefinition(enabled, baseRound.CreateDefinition(), baseDifficultyPercent, difficultyGrowthPerRound);
        }
    }
}
