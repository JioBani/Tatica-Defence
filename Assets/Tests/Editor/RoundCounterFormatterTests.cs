using NUnit.Framework;
using Scenes.Battle.Feature.Ui.RoundInfos;

namespace Tests.Editor
{
    /// <summary>
    /// DoD-S1/S2: 라운드 카운터 현재/전체 분수 문자열 조립 정확성.
    /// RoundCounterFormatter 는 순수 C# — 씬·싱글톤 의존 없음.
    /// </summary>
    public class RoundCounterFormatterTests
    {
        private RoundCounterFormatter _formatter;

        [SetUp]
        public void SetUp()
        {
            _formatter = new RoundCounterFormatter();
        }

        // TC-S1-101: 정규 구간 유효 입력 → "현재/전체" 분수 문자열 반환.
        // DoD-S1: 현재/전체 표기(예: 5/6). DoD-S2: 전체는 정규 라운드 수(분모=normalRoundCount).
        [TestCase(1, 6, "1/6", TestName = "첫 라운드(1/6)")]
        [TestCase(5, 6, "5/6", TestName = "요구사항 예시(5/6 — Req-188)")]
        [TestCase(6, 6, "6/6", TestName = "마지막 정규 라운드(currentRound == normalRoundCount 경계)")]
        [TestCase(1, 1, "1/1", TestName = "전체 라운드 수 최솟값 1")]
        public void Test_TC101_Build_ValidInputs_ReturnsCurrentSlashTotal(
            int currentRound, int normalRoundCount, string expectedText)
        {
            string result = _formatter.Build(currentRound, normalRoundCount);

            Assert.That(result, Is.EqualTo(expectedText),
                $"현재={currentRound}, 전체={normalRoundCount} → '{expectedText}' 형식이어야 한다 " +
                "(DoD-S1: 현재/전체 표기, DoD-S2: 전체는 정규 라운드 수).");
        }

        // TC-S1-102: 정규 라운드 수 1 미만 → ArgumentOutOfRangeException.
        // 전장 정의 결손(빈 배열·null)이 호출자에서 드러날 수 있도록 조립기가 먼저 예외를 던진다.
        [TestCase(0, TestName = "정규 라운드 수 0")]
        [TestCase(-1, TestName = "정규 라운드 수 음수")]
        public void Test_TC102_Build_NormalRoundCountLessThanOne_ThrowsArgumentOutOfRange(int invalidNormalRoundCount)
        {
            const int anyCurrentRound = 1;

            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => _formatter.Build(anyCurrentRound, invalidNormalRoundCount),
                $"정규 라운드 수={invalidNormalRoundCount} 은 유효하지 않아 예외를 던져야 한다 " +
                "(전장 정의 결손을 fail-loud로 드러내는 설계).");
        }

        // TC-S1-103: 현재 라운드 1 미만 → ArgumentOutOfRangeException.
        [Test]
        public void Test_TC103_Build_CurrentRoundLessThanOne_ThrowsArgumentOutOfRange()
        {
            const int invalidCurrentRound = 0;
            const int anyNormalRoundCount = 6;

            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => _formatter.Build(invalidCurrentRound, anyNormalRoundCount),
                "현재 라운드 0 은 1..normalRoundCount 범위 밖이므로 예외를 던져야 한다.");
        }

        // TC-S1-104: 현재 라운드 > 정규 라운드 수(엑스트라 구간) → ArgumentOutOfRangeException.
        // 엑스트라 구간 숨김은 호출자(RoundCounterUiManager) 책임이며,
        // 조립기에 범위 초과 값이 오면 호출 계약 위반으로 예외를 던진다.
        [TestCase(7, 6, TestName = "엑스트라 라운드(7 > 6)")]
        [TestCase(2, 1, TestName = "전체 초과(2 > 1)")]
        public void Test_TC104_Build_CurrentRoundExceedsNormalRoundCount_ThrowsArgumentOutOfRange(
            int currentRound, int normalRoundCount)
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(
                () => _formatter.Build(currentRound, normalRoundCount),
                $"현재={currentRound} > 전체={normalRoundCount} 는 엑스트라 구간 — 조립기 계약 위반으로 예외를 던져야 한다 " +
                "(엑스트라 숨김은 호출자 책임).");
        }
    }
}
