namespace Tatica.Battle.Units.Domain.Contracts
{
    /// <summary>유닛의 행동 상태가 바뀐 사건. 한 번의 전이는 이전 상태에서 나간 사건과 새 상태에 들어간 사건으로 나뉜다.</summary>
    public readonly struct UnitStateChange
    {
        public UnitStateChange(UnitSpawnId unit, UnitActionState state, bool isEntered)
        {
            Unit = unit;
            State = state;
            IsEntered = isEntered;
        }

        public UnitSpawnId Unit { get; }

        public UnitActionState State { get; }

        /// <summary>State에 들어갔으면 true, 나갔으면 false다.</summary>
        public bool IsEntered { get; }
    }
}
