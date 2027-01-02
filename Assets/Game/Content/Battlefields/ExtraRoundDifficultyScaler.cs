using System;

namespace Tatica.Content.Battlefields
{
    /// <summary>엑스트라 라운드 회차 서수에 따른 난이도 배수(비율 수정자 값)를 산출하는 순수 서비스. Unity 콜백 없이 new 로 생성·테스트한다.</summary>
    public class ExtraRoundDifficultyScaler
    {
        /// <summary>엑스트라 회차 서수(0-기반)의 난이도 배수를 비율 수정자 값으로 반환할 때 호출된다.</summary>
        /// <param name="config">엑스트라 구성(기본 난이도 비율·회차당 성장 계수). 널일 수 없다.</param>
        /// <param name="extraOrdinal">엑스트라 회차 서수(0-기반). 0 이상이어야 한다.</param>
        /// <returns>능력치에 ×(1+반환값) 으로 적용되는 비율 수정자 값. 서수가 오를수록 복리로 가파르게 증가한다.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="config"/> 가 널일 때.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="extraOrdinal"/> 가 음수이거나, 기본 비율이 유한한 0 이상이 아니거나, 성장 계수가 유한한 1 초과가 아닐 때.</exception>
        /// <exception cref="OverflowException">산출된 난이도 배수가 유한값을 벗어날 때(끝없는 연장의 극단 서수 등).</exception>
        public float GetDifficultyPercent(ExtraRoundDefinition config, int extraOrdinal)
        {
            // 인자 계약 위반은 조용히 넘기지 않고 드러낸다.
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }
            if (extraOrdinal < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(extraOrdinal), extraOrdinal, "엑스트라 회차 서수는 0 이상이어야 한다.");
            }

            // 회차별 상승 계약 보장: 기본 비율은 유한한 0 이상, 성장 계수는 유한한 1 초과여야 한다(1 이하면 회차별로 상승하지 않음).
            if (float.IsNaN(config.BaseDifficultyPercent) || float.IsInfinity(config.BaseDifficultyPercent) || config.BaseDifficultyPercent < 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(config), config.BaseDifficultyPercent, "엑스트라 기본 난이도 비율은 유한한 0 이상이어야 한다.");
            }
            if (float.IsNaN(config.DifficultyGrowthPerRound) || float.IsInfinity(config.DifficultyGrowthPerRound) || config.DifficultyGrowthPerRound <= 1f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(config), config.DifficultyGrowthPerRound, "엑스트라 회차당 난이도 성장 계수는 유한한 1 초과여야 한다(회차별 상승 보장).");
            }

            // 누적 능력치 배율 = (1 + 기본 난이도 비율) × 성장계수^서수. 비율 수정자 값 = 배율 - 1.
            double cumulativeFactor = (1.0 + config.BaseDifficultyPercent)
                                      * Math.Pow(config.DifficultyGrowthPerRound, extraOrdinal);
            float result = (float)(cumulativeFactor - 1.0);

            // 끝없는 연장에서 극단 서수로 배율이 유한값을 벗어나면 비정상 스탯 전파 전에 즉시 드러낸다.
            if (float.IsNaN(result) || float.IsInfinity(result))
            {
                throw new OverflowException(
                    $"[ExtraRoundDifficultyScaler] 난이도 배수가 유한값을 벗어났다(서수 {extraOrdinal}, 성장계수 {config.DifficultyGrowthPerRound}).");
            }

            return result;
        }
    }
}
