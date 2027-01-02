using Tatica.Battle.Units.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Synergies.Application.Contracts
{
    /// <summary>전장에 배치된 시너지 보유 소환수.</summary>
    public interface ISynergyHolder
    {
        UnitSpawnId Id { get; }

        IUnitStats Stats { get; }
    }
}
