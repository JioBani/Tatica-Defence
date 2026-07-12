using System;
using NUnit.Framework;
using Common.Data.Battlefields;

namespace Tests.Editor
{
    public class ExtraRoundDifficultyScalerTests
    {
        private ExtraRoundDifficultyScaler _scaler;

        [SetUp]
        public void SetUp()
        {
            _scaler = new ExtraRoundDifficultyScaler();
        }

        private static ExtraRoundConfig CreateConfig(float baseDifficultyPercent, float difficultyGrowthPerRound)
        {
            return new ExtraRoundConfig
            {
                baseDifficultyPercent = baseDifficultyPercent,
                difficultyGrowthPerRound = difficultyGrowthPerRound,
            };
        }

        // TC-001 (Req-165 복리 산식): 서수별 복리 산식 기대값 — (1+base)×growth^ordinal−1
        [TestCase(0, 0.5f, 1.5f, 0.5f, TestName = "서수0_기준값")]
        [TestCase(1, 0.5f, 1.5f, 1.25f, TestName = "서수1_복리")]
        [TestCase(2, 0.5f, 1.5f, 2.375f, TestName = "서수2_복리")]
        [TestCase(0, 0.0f, 2.0f, 0.0f, TestName = "서수0_기본비율0_정규동일시작")]
        public void Test_TC001_CompoundFormula_ReturnsExpectedPercent(
            int extraOrdinal, float basePct, float growth, float expectedPercent)
        {
            var config = CreateConfig(basePct, growth);

            float result = _scaler.GetDifficultyPercent(config, extraOrdinal);

            Assert.That(result, Is.EqualTo(expectedPercent).Within(0.001f));
        }

        // TC-002 (Req-165 단조증가): 서수가 오를수록 난이도 배수가 가파르게 상승한다
        [Test]
        public void Test_TC002_MonotonicIncrease_HigherOrdinalYieldsHigherDifficulty()
        {
            var config = CreateConfig(baseDifficultyPercent: 0.5f, difficultyGrowthPerRound: 1.5f);

            float result0 = _scaler.GetDifficultyPercent(config, extraOrdinal: 0);
            float result1 = _scaler.GetDifficultyPercent(config, extraOrdinal: 1);
            float result2 = _scaler.GetDifficultyPercent(config, extraOrdinal: 2);

            Assert.That(result1, Is.GreaterThan(result0), "서수 1이 서수 0보다 높아야 한다");
            Assert.That(result2, Is.GreaterThan(result1), "서수 2가 서수 1보다 높아야 한다");
        }

        // TC-003 (계약): config null → ArgumentNullException
        [Test]
        public void Test_TC003_NullConfig_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _scaler.GetDifficultyPercent(null, 0));
        }

        // TC-004 (계약): extraOrdinal 음수 → ArgumentOutOfRangeException
        [TestCase(-1, TestName = "서수_마이너스1")]
        [TestCase(-100, TestName = "서수_마이너스100")]
        public void Test_TC004_NegativeOrdinal_ThrowsArgumentOutOfRangeException(int negativeOrdinal)
        {
            var config = CreateConfig(0.5f, 1.5f);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => _scaler.GetDifficultyPercent(config, negativeOrdinal));
        }

        // TC-005 (계약): baseDifficultyPercent < 0 → ArgumentOutOfRangeException
        [Test]
        public void Test_TC005_NegativeBaseDifficultyPercent_ThrowsArgumentOutOfRangeException()
        {
            const float negativeBasePct = -0.1f;
            var config = CreateConfig(negativeBasePct, 1.5f);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => _scaler.GetDifficultyPercent(config, 0));
        }

        // TC-006 (계약): baseDifficultyPercent NaN/Inf → ArgumentOutOfRangeException
        [TestCase(float.NaN, TestName = "basePct_NaN")]
        [TestCase(float.PositiveInfinity, TestName = "basePct_PositiveInf")]
        [TestCase(float.NegativeInfinity, TestName = "basePct_NegativeInf")]
        public void Test_TC006_NonFiniteBaseDifficultyPercent_ThrowsArgumentOutOfRangeException(
            float nonFiniteBasePct)
        {
            var config = CreateConfig(nonFiniteBasePct, 1.5f);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => _scaler.GetDifficultyPercent(config, 0));
        }

        // TC-007 (계약 — Req-165 회차별 상승 보장): difficultyGrowthPerRound ≤ 1 → ArgumentOutOfRangeException
        [TestCase(1.0f, TestName = "성장계수_1_상승없음")]
        [TestCase(0.5f, TestName = "성장계수_0.5_감소")]
        [TestCase(0.0f, TestName = "성장계수_0")]
        public void Test_TC007_GrowthAtOrBelowOne_ThrowsArgumentOutOfRangeException(float invalidGrowth)
        {
            var config = CreateConfig(0.5f, invalidGrowth);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => _scaler.GetDifficultyPercent(config, 0));
        }

        // TC-008 (계약): difficultyGrowthPerRound NaN/Inf → ArgumentOutOfRangeException
        [TestCase(float.NaN, TestName = "growth_NaN")]
        [TestCase(float.PositiveInfinity, TestName = "growth_PositiveInf")]
        [TestCase(float.NegativeInfinity, TestName = "growth_NegativeInf")]
        public void Test_TC008_NonFiniteGrowthPerRound_ThrowsArgumentOutOfRangeException(
            float nonFiniteGrowth)
        {
            var config = CreateConfig(0.5f, nonFiniteGrowth);

            Assert.Throws<ArgumentOutOfRangeException>(
                () => _scaler.GetDifficultyPercent(config, 0));
        }

        // TC-009 (계약): 극단 서수에서 결과가 float 유한값 초과 → OverflowException
        // 1.5^400 ≈ 2.2e70 >> float.MaxValue(3.4e38) → (float) = +Infinity → OverflowException
        [Test]
        public void Test_TC009_ExtremeOrdinalOverflowsFloat_ThrowsOverflowException()
        {
            const float basePct = 0.5f;
            const float growth = 1.5f;
            const int extremeOrdinal = 400;
            var config = CreateConfig(basePct, growth);

            Assert.Throws<OverflowException>(
                () => _scaler.GetDifficultyPercent(config, extremeOrdinal));
        }
    }
}
