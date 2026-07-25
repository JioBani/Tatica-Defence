using Common.Data.Configs;
using NUnit.Framework;
using UnityEngine;

namespace Tests.Editor
{
    /// <summary>
    /// DoD-S1: 다음 라운드 마나 수입 예상치 조회 표면 — 기본 마나 + 이자(연승/연패 미포함) 산식 정확성.
    /// 예상치와 실지급이 동일 계산 경로(ManaIncomeConfig.GetRoundStartIncome)를 공유함을 확인한다.
    /// </summary>
    public class ManaIncomeCalculationTests
    {
        private ManaIncomeConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<ManaIncomeConfig>();
            _config.baseManaPerRound = new int[] { 3, 4, 5 };
            _config.manaPerInterestStep = 10;
            _config.interestPerStep = 1;
            _config.maxInterest = 3;
            // 연승/연패 배열은 winStreak=loseStreak=0 전달 시 참조되지 않으므로 빈 배열로 충분.
            _config.winStreakBonusByCount = new int[] { };
            _config.loseStreakBonusByCount = new int[] { };
        }

        [TearDown]
        public void TearDown()
        {
            if (_config != null)
            {
                Object.DestroyImmediate(_config);
            }
        }

        // TC-S1-101: 기본 마나 + 이자 산식 정확성 — 다양한 입력에서 올바른 값을 반환한다.
        [TestCase(0, 0, 3, TestName = "라운드0 보유마나0: 기본 마나만(이자 없음)")]
        [TestCase(0, 10, 4, TestName = "라운드0 보유마나10: 기본 마나3 + 이자1")]
        [TestCase(1, 20, 6, TestName = "라운드1 보유마나20: 기본 마나4 + 이자2")]
        public void Test_TC101_GetRoundStartIncome_BaseManaAndInterest(int roundIndex, int currentMana, int expectedIncome)
        {
            int income = _config.GetRoundStartIncome(roundIndex, currentMana, 0, 0);

            Assert.That(income, Is.EqualTo(expectedIncome),
                $"라운드={roundIndex}, 보유마나={currentMana} → 기대 수입={expectedIncome} (기본 마나 + 이자)");
        }

        // TC-S1-102: 이자 상한(maxInterest) 초과 시 이자가 상한 단계로 고정된다.
        [Test]
        public void Test_TC102_GetRoundStartIncome_InterestCappedAtMaxInterest()
        {
            // floor(50/10)=5 단계이지만 maxInterest=3으로 상한 → 이자=3
            const int manaExceedingInterestCap = 50;
            const int expectedBaseMana = 3;
            const int expectedInterest = 3;

            int income = _config.GetRoundStartIncome(0, manaExceedingInterestCap, 0, 0);

            Assert.That(income, Is.EqualTo(expectedBaseMana + expectedInterest),
                "보유 마나가 maxInterest 단계를 초과해도 이자는 maxInterest 한도로 고정되어야 한다.");
        }

        // TC-S1-103: 라운드 인덱스가 테이블 범위를 초과하면 baseManaPerRound 마지막 값으로 클램프된다.
        [Test]
        public void Test_TC103_GetRoundStartIncome_RoundIndexOutOfRange_ClampsToLastBaseMana()
        {
            const int outOfRangeRoundIndex = 999;
            const int expectedBaseMana = 5; // baseManaPerRound 마지막 값

            int income = _config.GetRoundStartIncome(outOfRangeRoundIndex, 0, 0, 0);

            Assert.That(income, Is.EqualTo(expectedBaseMana),
                "라운드 인덱스가 baseManaPerRound 범위를 초과하면 마지막 기본 마나 값으로 클램프되어야 한다.");
        }

        // TC-S1-104: winStreak=0, loseStreak=0 전달 시 보너스가 가산되지 않는다 — 예상치·실지급 공통 경로 확인.
        [Test]
        public void Test_TC104_GetRoundStartIncome_ZeroStreaks_NoStreakBonus()
        {
            // 연승/연패 배열에 값이 있어도 인자 0 전달 시 가산 안 됨을 확인한다.
            _config.winStreakBonusByCount = new int[] { 0, 5 };   // index 1 → +5 (연승 1회)
            _config.loseStreakBonusByCount = new int[] { 0, 3 };  // index 1 → +3 (연패 1회)
            const int expectedIncome = 3; // baseMana only, 보너스 0

            int income = _config.GetRoundStartIncome(0, 0, 0, 0);

            Assert.That(income, Is.EqualTo(expectedIncome),
                "연승/연패 인자가 0이면 보너스가 가산되지 않아 기본 마나+이자만 반환해야 한다 " +
                "(예상치=실지급 공통 경로: 연승/연패 미포함).");
        }

        // TC-S1-105: 예상치(nextRoundIndex)와 실지급(currentRoundIndex)은 동일 함수로 계산되며 인덱스만 다르다.
        [Test]
        public void Test_TC105_Estimate_AndActualPayment_UseSameFormula_DifferingOnlyInRoundIndex()
        {
            const int currentRoundIndex = 0;
            const int currentMana = 10;
            // 실지급: roundIndex=0, baseMana=3, 이자=1 → 4
            const int expectedActualPayment = 4;
            // 예상치: roundIndex=1, baseMana=4, 이자=1 → 5
            const int expectedEstimate = 5;

            int actualPayment = _config.GetRoundStartIncome(currentRoundIndex, currentMana, 0, 0);
            int estimate = _config.GetRoundStartIncome(currentRoundIndex + 1, currentMana, 0, 0);

            Assert.That(actualPayment, Is.EqualTo(expectedActualPayment),
                "현재 회차 실지급은 GetRoundStartIncome(currentIndex, mana, 0, 0)으로 산출한다.");
            Assert.That(estimate, Is.EqualTo(expectedEstimate),
                "다음 회차 예상치는 동일 함수에 roundIndex+1을 넣어 산출한다 — 단일 계산 출처 확인.");
        }
    }
}
