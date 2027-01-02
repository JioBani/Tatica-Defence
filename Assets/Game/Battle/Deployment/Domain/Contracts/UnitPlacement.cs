using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Deployment.Domain.Contracts
{
    /// <summary>한 소환수가 새로 놓인 칸.</summary>
    public readonly struct UnitPlacement
    {
        public UnitPlacement(UnitSpawnId unit, CellId cell)
        {
            Unit = unit;
            Cell = cell;
        }

        public UnitSpawnId Unit { get; }

        public CellId Cell { get; }
    }
}
