namespace Tatica.Battle.Combat.Domain.Contracts
{
    /// <summary>거리 비교에 쓰는 전장 평면의 위치.</summary>
    public readonly struct CombatPosition
    {
        public CombatPosition(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }

        public float Y { get; }
    }
}
