using System;
using Tatica.Battle.SummonTerminal.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.SummonTerminal;

namespace Tatica.Battle.SummonTerminal.Application.Contracts
{
    /// <summary>
    /// 소환 터미널의 상태와 행동. 화면과 QA가 같은 행동을 쓴다.
    /// Try로 시작하는 행동은 거절하면 아무것도 바꾸거나 알리지 않고, 받아들이면 모든 상태를 확정한 뒤 알린다.
    /// 알림을 받는 중에 요청한 행동은 TradeInProgress로 거절한다.
    /// </summary>
    public interface ISummonTerminal : ISummonOffers
    {
        /// <summary>정비 중이라 터미널을 쓸 수 있는지 나타낸다. 첫 정비 전에는 false다.</summary>
        bool IsAvailable { get; }

        /// <summary>잠그면 다음 정비의 자동 스캔을 한 번 건너뛰고 잠금이 풀린다.</summary>
        bool IsScanLocked { get; }

        /// <summary>전장에 놓을 수 있는 소환수 수.</summary>
        int DeploymentLimit { get; }

        /// <summary>다음 배치 상한 증가의 비용. 더 늘릴 수 없으면 0이다.</summary>
        int DeploymentLimitCost { get; }

        bool IsMaxDeploymentLimit { get; }

        /// <summary>현재 배치 레벨의 성급별 등장 확률. 정해진 확률이 없으면 null이고 모두 1성으로 나온다.</summary>
        StarRate? StarRate { get; }

        event Action<bool> AvailabilityChanged;

        event Action<bool> ScanLockChanged;

        /// <summary>배치 상한과 함께 다음 비용, 성급별 등장 확률도 달라진 뒤 알린다.</summary>
        event Action DeploymentLimitChanged;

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
