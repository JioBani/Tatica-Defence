using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Fusion.Domain.Contracts
{
    /// <summary>합성 규칙이 보는 소환수.</summary>
    public readonly struct FusionCandidate
    {
        public FusionCandidate(UnitSpawnId unit, int unitDefinitionId, int star, int cellOrder)
        {
            Unit = unit;
            UnitDefinitionId = unitDefinitionId;
            Star = star;
            CellOrder = cellOrder;
        }

        public UnitSpawnId Unit { get; }

        public int UnitDefinitionId { get; }

        public int Star { get; }

        /// <summary>놓인 칸의 위치 순서. 작은 쪽이 합성에서 살아남는다.</summary>
        public int CellOrder { get; }
    }
}
