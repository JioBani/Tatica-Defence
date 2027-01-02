using System.Collections.Generic;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Synergies;

namespace Tatica.Battle.Synergies.Application.Contracts
{
    /// <summary>한 전장의 시너지 판정. 배치 변화를 모아 두었다가 ApplyChanges에서 차이만 반영한다.</summary>
    public interface ISynergySession
    {
        /// <summary>전투 시작 때의 구성을 유지하는 중인지 나타낸다.</summary>
        bool IsInCombat { get; }

        /// <summary>전장에 놓인 소환수를 기록한다. 효과는 ApplyChanges에서 반영한다.</summary>
        void Deploy(UnitSpawnId unit, int unitId, IEnumerable<SynergyDefinition> synergies);

        /// <summary>전장을 떠난 소환수를 기록한다. 효과는 ApplyChanges에서 반영한다.</summary>
        void Withdraw(UnitSpawnId unit);

        /// <summary>지금까지의 배치를 반영하고 전투가 끝날 때까지 그 구성을 유지한다.</summary>
        void BeginCombat();

        /// <summary>전투 동안 미룬 배치 변화를 반영한다.</summary>
        void EndCombat();

        /// <summary>기록한 배치와 반영한 상태의 차이를 적용한다. 적용 중에 다시 요청하면 현재 처리가 끝난 뒤 이어서 실행한다.</summary>
        void ApplyChanges();
    }
}
