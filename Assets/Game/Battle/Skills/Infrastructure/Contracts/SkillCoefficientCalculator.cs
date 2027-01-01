using Common.Data.Skills;
using Tatica.Battle.Units.Application.Contracts;

namespace Tatica.Battle.Skills.Infrastructure.Contracts
{
    /// <summary>
    /// SkillCoefficient의 최종값을 산출하는 유틸리티.
    /// 최종값 = baseValue + Σ(stats.Get(scaling.statKind).CurrentValue × scaling.coefficient)
    /// </summary>
    public static class SkillCoefficientCalculator
    {
        /// <summary>
        /// SkillCoefficient와 유닛 능력치를 받아 최종 계수값을 계산한다.
        /// 스킬이 정의에 없는 능력치를 가리키면 피해를 줄여 진행하지 않고 예외를 던진다.
        /// </summary>
        public static float Calculate(SkillCoefficient coeff, IUnitStats stats)
        {
            float total = coeff.baseValue;

            if (coeff.scalings == null) return total;

            for (int i = 0; i < coeff.scalings.Length; i++)
            {
                total += stats.Get(coeff.scalings[i].statKind).CurrentValue * coeff.scalings[i].coefficient;
            }

            return total;
        }
    }
}
