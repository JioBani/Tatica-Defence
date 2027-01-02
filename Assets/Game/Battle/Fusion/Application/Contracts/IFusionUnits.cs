using System;
using System.Collections.Generic;
using Tatica.Battle.Fusion.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Fusion.Application.Contracts
{
    /// <summary>합성이 읽고 바꾸는 보유 소환수.</summary>
    public interface IFusionUnits
    {
        /// <summary>대기석과 전장의 소환수. 보유한 순서로 돌려준다.</summary>
        IReadOnlyList<FusionCandidate> GetCandidates();

        /// <summary>재료를 보유 목록과 칸에서 뺀다. 돌려준 동작을 호출해야 제거가 알려지고 객체가 풀로 돌아간다.</summary>
        Action Release(UnitSpawnId unit);

        /// <summary>성급을 한 단계 올린다. 돌려준 동작을 호출해야 승급이 알려진다.</summary>
        Action UpgradeStar(UnitSpawnId unit);

        /// <summary>강화 수치를 더한다. 돌려준 동작을 호출해야 강화가 알려진다.</summary>
        Action Reinforce(UnitSpawnId unit, int amount);

        /// <summary>전투 중이라 합성하지 못했음을 알린다.</summary>
        void NotifyBlocked(UnitSpawnId unit);
    }
}
