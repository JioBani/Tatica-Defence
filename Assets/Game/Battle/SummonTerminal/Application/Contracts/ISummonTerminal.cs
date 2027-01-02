using Tatica.Battle.SummonTerminal.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.SummonTerminal.Application.Contracts
{
    /// <summary>
    /// 소환 터미널의 행동. 화면과 QA가 같은 행동을 쓴다. 행동하는 곳만 받고, 읽기만 하면 ISummonTerminalStatus나 ISummonOffers를 받는다.
    /// Try로 시작하는 행동은 거절하면 아무것도 바꾸거나 알리지 않고, 받아들이면 모든 상태를 확정한 뒤 알린다.
    /// 알림을 받는 중에 요청한 행동은 TradeInProgress로 거절한다.
    /// </summary>
    public interface ISummonTerminal : ISummonTerminalStatus, ISummonOffers
    {
        /// <summary>카드 한 장을 사서 대기석에 소환한다.</summary>
        bool TrySummon(SummonOfferId offerId, out SummonFailure failure);

        /// <summary>마나를 내고 카드를 모두 바꾼다. 잠금은 그대로 둔다.</summary>
        bool TryScan(out SummonFailure failure);

        bool TryToggleScanLock(out SummonFailure failure);

        bool TryIncreaseDeploymentLimit(out SummonFailure failure);

        /// <summary>보유한 소환수를 마나로 돌려받는다.</summary>
        bool TryRefund(UnitSpawnId unitId, out SummonFailure failure);
    }
}
