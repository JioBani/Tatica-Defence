using System;

namespace Tatica.Battle.Deployment.Domain.Contracts
{
    /// <summary>소환수 하나가 놓이는 칸. 번호는 대기석과 전장에서 각각 0부터 센다.</summary>
    public readonly struct CellId : IEquatable<CellId>
    {
        public CellId(Placement placement, int index)
        {
            Placement = placement;
            Index = index;
        }

        public Placement Placement { get; }

        public int Index { get; }

        public bool Equals(CellId other)
        {
            return Placement == other.Placement && Index == other.Index;
        }

        public override bool Equals(object other)
        {
            return other is CellId id && Equals(id);
        }

        public override int GetHashCode()
        {
            return ((int)Placement * 397) ^ Index;
        }

        public override string ToString()
        {
            return $"{Placement} {Index}";
        }
    }
}
