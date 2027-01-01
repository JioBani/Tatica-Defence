using System;

namespace Scenes.Battle.Feature.Ui.RoundInfos
{
    /// <summary>
    /// 엑스트라 배수·최종 보상 계산 결과. SubFeature-29가 계산해 정산 조립에 공급하는 선택 입력이다.
    /// 값 계산은 SF-29 소관이며, 이 구조는 그 결과를 나르기만 한다.
    /// </summary>
    public readonly struct ExtraFinalReward
    {
        /// <summary>엑스트라 보상 배수.</summary>
        public readonly float Multiplier;

        /// <summary>배수 적용 최종 보상 — 마나.</summary>
        public readonly int FinalMana;

        /// <summary>배수 적용 최종 보상 — 경험치.</summary>
        public readonly int FinalExperience;

        public ExtraFinalReward(float multiplier, int finalMana, int finalExperience)
        {
            Multiplier = multiplier;
            FinalMana = finalMana;
            FinalExperience = finalExperience;
        }
    }

    /// <summary>
    /// 정산 화면 표시 데이터(BattleSettlementResult)를 만드는 순수 조립 계층.
    /// 라운드 진행 스냅샷과 확정 기본 보상 스냅샷을 받아 전투 정보·기본 보상을 도출하고,
    /// SubFeature-29가 계산한 최종 보상 결과는 선택 입력으로 소비한다(값 계산은 하지 않는다).
    /// UI는 이 계층이 만든 완성 DTO를 받아 표시만 하도록 조립 책임을 뷰에서 분리한다.
    /// </summary>
    public class BattleSettlementAssembler
    {
        /// <summary>승리 종료 시점의 진행 스냅샷·확정 기본 보상과 (있으면) SF-29 최종 보상을 정산 표시 데이터로 조립한다.</summary>
        public BattleSettlementResult Assemble(int roundIndex, int currentExtraOrdinal, int baseMana, int baseExperience,
            ExtraFinalReward? finalReward)
        {
            // 라운드 인덱스는 도달(클리어)한 마지막 회차를 가리키므로 총 클리어 라운드 수로 해석한다.
            // 현재 회차의 엑스트라 서수(정규 구간이면 음수)를 도달 엑스트라 회차로 그대로 옮긴다.
            int totalClearedRounds = roundIndex;
            int extraOrdinalReached = currentExtraOrdinal;

            BattleSettlementResult result;
            if (finalReward.HasValue)
            {
                // SF-29가 공급한 배수·최종 보상이 있으면 3단 보상 계약으로 조립한다(불변식 검증은 DTO 생성자가 수행).
                ExtraFinalReward final = finalReward.Value;
                result = new BattleSettlementResult(totalClearedRounds, extraOrdinalReached, baseMana, baseExperience,
                    final.Multiplier, final.FinalMana, final.FinalExperience);
            }
            else
            {
                // SF-29 미연동(또는 엑스트라 미진행) — 기본 보상만 담는다(가짜 배수·최종 노출 금지).
                result = new BattleSettlementResult(totalClearedRounds, extraOrdinalReached, baseMana, baseExperience);
            }
            return result;
        }
    }
}
