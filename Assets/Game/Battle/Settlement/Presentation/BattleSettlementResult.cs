using System;

namespace Tatica.Battle.Settlement.Presentation
{
    /// <summary>
    /// 전장 종료 정산 화면이 표시할 데이터 계약(불변).
    /// 전투 정보(총 클리어 라운드 수·도달 엑스트라 회차)와 확정 기본 보상을 담고,
    /// 엑스트라 배수·최종 보상은 SubFeature-29가 계산해 채우는 자리다(값이 있을 때만 HasFinalReward=true).
    /// 값 계산은 이 계약의 책임이 아니다 — 표시할 값을 담아 나른다. 불가능한 값 상태는 생성 시점에 차단한다.
    /// </summary>
    public class BattleSettlementResult
    {
        /// <summary>실제로 이긴 라운드 수(정규+엑스트라). 도달했지만 이기지 못한 회차는 빠진다.</summary>
        public int TotalClearedRounds { get; }

        /// <summary>도달 엑스트라 회차(0-기반). 엑스트라 미진행이면 음수.</summary>
        public int ExtraOrdinalReached { get; }

        /// <summary>확정 기본 보상 — 마나.</summary>
        public int BaseMana { get; }

        /// <summary>확정 기본 보상 — 경험치.</summary>
        public int BaseExperience { get; }

        /// <summary>엑스트라 배수·최종 보상 값 존재 여부. SubFeature-29 연동 & 엑스트라 진행 시 true.</summary>
        public bool HasFinalReward { get; }

        /// <summary>엑스트라 보상 배수. HasFinalReward=true 일 때만 유효.</summary>
        public float ExtraRewardMultiplier { get; }

        /// <summary>배수 적용 최종 보상 — 마나. HasFinalReward=true 일 때만 유효.</summary>
        public int FinalMana { get; }

        /// <summary>배수 적용 최종 보상 — 경험치. HasFinalReward=true 일 때만 유효.</summary>
        public int FinalExperience { get; }

        /// <summary>기본 보상만 담는 생성자(엑스트라 배수·최종 미연동 — SubFeature-29 이전).</summary>
        public BattleSettlementResult(int totalClearedRounds, int extraOrdinalReached, int baseMana, int baseExperience)
        {
            ValidateBase(totalClearedRounds, baseMana, baseExperience);

            TotalClearedRounds = totalClearedRounds;
            ExtraOrdinalReached = extraOrdinalReached;
            BaseMana = baseMana;
            BaseExperience = baseExperience;
            HasFinalReward = false;
        }

        /// <summary>엑스트라 배수·최종 보상까지 담는 생성자(SubFeature-29 연동 시 사용).</summary>
        public BattleSettlementResult(int totalClearedRounds, int extraOrdinalReached, int baseMana, int baseExperience,
            float extraRewardMultiplier, int finalMana, int finalExperience)
        {
            ValidateBase(totalClearedRounds, baseMana, baseExperience);

            // 최종 보상은 엑스트라 진행 시에만 성립하며, 배수·최종 값이 유효(유한·양수)해야 화면에 노출할 수 있다.
            if (extraOrdinalReached < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(extraOrdinalReached),
                    $"최종 보상은 엑스트라 진행(서수 0 이상) 시에만 성립한다: {extraOrdinalReached}");
            }
            if (float.IsNaN(extraRewardMultiplier) || float.IsInfinity(extraRewardMultiplier) || extraRewardMultiplier <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(extraRewardMultiplier),
                    $"엑스트라 보상 배수는 유한한 양수여야 한다: {extraRewardMultiplier}");
            }
            if (finalMana < 0 || finalExperience < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(finalMana),
                    $"최종 보상은 음수일 수 없다(마나 {finalMana}, 경험치 {finalExperience}).");
            }

            TotalClearedRounds = totalClearedRounds;
            ExtraOrdinalReached = extraOrdinalReached;
            BaseMana = baseMana;
            BaseExperience = baseExperience;
            HasFinalReward = true;
            ExtraRewardMultiplier = extraRewardMultiplier;
            FinalMana = finalMana;
            FinalExperience = finalExperience;
        }

        /// <summary>두 생성자 공통 기본 필드 불변식 검증.</summary>
        private static void ValidateBase(int totalClearedRounds, int baseMana, int baseExperience)
        {
            if (totalClearedRounds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalClearedRounds),
                    $"총 클리어 라운드 수는 음수일 수 없다: {totalClearedRounds}");
            }
            if (baseMana < 0 || baseExperience < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(baseMana),
                    $"기본 보상은 음수일 수 없다(마나 {baseMana}, 경험치 {baseExperience}).");
            }
        }
    }
}
