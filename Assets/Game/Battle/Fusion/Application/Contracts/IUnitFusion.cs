using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Fusion.Application.Contracts
{
    /// <summary>소환수를 놓는 행동에서 쓰는 합성.</summary>
    public interface IUnitFusion
    {
        /// <summary>합성을 확정하고 알리는 중인지 여부.</summary>
        bool IsProcessing { get; }

        /// <summary>재료를 소모해 대상을 강화한다. 강화할 수 없는 조합이면 아무것도 바꾸지 않고 false를 돌려준다.</summary>
        bool TryEnhance(UnitSpawnId material, UnitSpawnId target);
    }
}
