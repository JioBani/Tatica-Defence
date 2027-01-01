using System;

namespace Tatica.Battle.SummonTerminal.Application.Contracts
{
    /// <summary>만들었지만 아직 플레이어의 것이 아닌 소환수. Commit과 Discard 중 하나를 한 번만 호출한다.</summary>
    public interface IPreparedSummon
    {
        /// <summary>대기석에 놓고 보유 목록에 넣는다. 돌려준 동작은 배치와 소환을 알린다.</summary>
        Action Commit();

        /// <summary>아무에게도 알리지 않고 풀로 돌려보낸다.</summary>
        void Discard();
    }
}
