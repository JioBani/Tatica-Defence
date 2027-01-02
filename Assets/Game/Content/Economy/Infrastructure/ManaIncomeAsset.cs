using UnityEngine;

namespace Tatica.Content.Economy.Infrastructure
{
    /// <summary>마나 수입표의 제작 원본. 실행 코드는 CreateDefinition으로 만든 정의를 읽는다.</summary>
    [CreateAssetMenu(menuName = "GameConfig/ManaIncomeAsset")]
    public class ManaIncomeAsset : ScriptableObject
    {
        [Header("기본 수입")]
        [Tooltip("인덱스 = 라운드 번호, 값 = 해당 라운드 기본 지급 마나")]
        public int[] baseManaPerRound;

        [Header("이자 관련")]
        public int manaPerInterestStep = 10;   // 10마나당 이자
        public int interestPerStep = 1;        // 10마나당 1마나
        public int maxInterest = 3;            // 최대 3마나

        [Header("연승/연패 보너스")]
        public int[] winStreakBonusByCount;    // 인덱스 = 연승길이
        public int[] loseStreakBonusByCount;   // 인덱스 = 연패길이

        /// <summary>현재 입력값을 복사한 정의를 만든다.</summary>
        public ManaIncomeDefinition CreateDefinition()
        {
            return new ManaIncomeDefinition(
                baseManaPerRound, manaPerInterestStep, interestPerStep, maxInterest,
                winStreakBonusByCount, loseStreakBonusByCount);
        }
    }
}
