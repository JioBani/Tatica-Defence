using System;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.SummonTerminal.Application.Contracts
{
    /// <summary>
    /// 터미널이 소환수를 만들고 돌려보낼 때 씬에 요구하는 작업.
    /// 상태를 바꾸는 일과 알리는 일을 나눠, 마나와 카드까지 확정된 뒤에 알릴 수 있게 한다.
    /// </summary>
    public interface ISummonedUnits
    {
        bool HasBenchSpace { get; }

        /// <summary>소환수를 만들되 대기석과 보유 목록에는 아직 넣지 않는다. 실패하면 만든 것을 정리하고 예외를 던진다.</summary>
        IPreparedSummon Prepare(int unitDefinitionId, int star);

        /// <summary>지금 보유한 소환수가 아니면 null이다.</summary>
        RefundableUnit FindRefundable(UnitSpawnId unitId);

        /// <summary>보유 목록과 칸에서 뺀다. 돌려준 동작은 제거를 알리고 객체를 풀로 돌려보낸다.</summary>
        Action Release(UnitSpawnId unitId);
    }
}
