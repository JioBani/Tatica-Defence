using System;
using Tatica.Content.SummonTerminal;

namespace Tatica.Battle.SummonTerminal.Application.Contracts
{
    /// <summary>소환 터미널의 상태를 읽고 변화를 듣는 창구. 표시하거나 조건으로만 쓰는 곳은 이 계약을 받는다.</summary>
    public interface ISummonTerminalStatus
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
    }
}
