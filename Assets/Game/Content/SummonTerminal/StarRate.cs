namespace Tatica.Content.SummonTerminal
{
    /// <summary>한 배치 레벨부터 적용하는 성급별 등장 확률. 비율은 0부터 1까지이고, 기본값은 항상 1성이다.</summary>
    public readonly struct StarRate
    {
        public StarRate(int level, float twoStar, float threeStar)
        {
            Level = level;
            TwoStar = twoStar;
            ThreeStar = threeStar;
        }

        public int Level { get; }

        public float OneStar => 1f - TwoStar - ThreeStar;

        public float TwoStar { get; }

        public float ThreeStar { get; }
    }
}
