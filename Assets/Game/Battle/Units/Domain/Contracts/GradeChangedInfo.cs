namespace Tatica.Battle.Units.Domain.Contracts
{
    /// <summary>승급이나 강화가 끝난 뒤의 성급과 강화 단계.</summary>
    public readonly struct GradeChangedInfo
    {
        public GradeChangedInfo(int star, int reinforcement)
        {
            Star = star;
            Reinforcement = reinforcement;
        }

        public int Star { get; }

        public int Reinforcement { get; }
    }
}
