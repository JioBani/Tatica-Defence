namespace Scenes.Battle.Feature.Ui.RoundInfos
{
    /// <summary>라운드 카운터의 현재/전체 분수 문자열을 조립한다.</summary>
    public class RoundCounterFormatter
    {
        /// <summary>현재 라운드 번호와 정규 라운드 수로 "현재/전체" 분수 문자열을 만든다.</summary>
        /// <remarks>정규 구간의 유효 분수만 조립한다 — 엑스트라/종료 구간 숨김은 호출자(UiManager) 책임이며, 범위 밖 입력은 호출 계약 위반으로 예외를 던진다.</remarks>
        public string Build(int currentRound, int normalRoundCount)
        {
            if (normalRoundCount < 1)
            {
                throw new System.ArgumentOutOfRangeException(nameof(normalRoundCount), normalRoundCount, "정규 라운드 수는 1 이상이어야 합니다.");
            }
            if (currentRound < 1 || currentRound > normalRoundCount)
            {
                throw new System.ArgumentOutOfRangeException(nameof(currentRound), currentRound, "현재 라운드는 1..정규 라운드 수 범위여야 합니다(엑스트라/종료 구간 숨김은 호출자 책임).");
            }

            return $"{currentRound}/{normalRoundCount}";
        }
    }
}
