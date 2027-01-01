using System;
using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Battle.Rounds.Domain
{
    /// <summary>
    /// 한 전장의 회차, 재도전, 누적 패배와 엑스트라 진행을 소유하고 다음 단계를 판정한다.
    /// 현재 단계는 보관하지 않는다. 정규 라운드 수와 엑스트라 설정은 판정할 때마다 값으로 받는다.
    /// </summary>
    public sealed class RoundProgress
    {
        /// <summary>전장 패배로 끝나는 누적 패배 횟수.</summary>
        public const int MaxFailureCount = 3;

        private const int NoExtraOrdinal = -1;

        private bool _isRetryPending;

        /// <summary>현재 회차이자 전장 정의의 배열 위치. 첫 정비에서 0이 1로 오르므로 위치 0은 쓰이지 않는다.</summary>
        public int RoundIndex { get; private set; }

        public int FailureCount { get; private set; }

        /// <summary>엑스트라 구간을 진행 중인지 나타낸다. 전장이 끝나면 회차가 그대로여도 false가 된다.</summary>
        public bool IsExtraActive { get; private set; }

        /// <summary>누적 패배를 지운다. 회차와 예약된 재도전은 유지한다.</summary>
        public void ResetFailures()
        {
            FailureCount = 0;
        }

        /// <summary>엑스트라 진행 표시를 내린다.</summary>
        public void DeactivateExtra()
        {
            IsExtraActive = false;
        }

        /// <summary>패배를 기록하고 다음 정비에서 같은 회차를 다시 하도록 예약한다.</summary>
        public void RecordFailure()
        {
            FailureCount++;
            _isRetryPending = true;
        }

        /// <summary>정비에 들어갈 회차를 확정한다. 재도전이면 회차를 유지하고, 아니면 1 올린다.</summary>
        public void AdvanceToMaintenance(int normalRoundCount)
        {
            if (_isRetryPending)
            {
                _isRetryPending = false;
                return;
            }

            RoundIndex++;
            IsExtraActive = IsInExtra(normalRoundCount);
        }

        /// <summary>엑스트라의 0부터 시작하는 순번을 반환한다. 정규 구간이면 -1이다.</summary>
        public int GetExtraOrdinal(int normalRoundCount)
        {
            return IsInExtra(normalRoundCount) ? RoundIndex - normalRoundCount : NoExtraOrdinal;
        }

        /// <summary>더 허용되는 패배 횟수. 엑스트라는 정규 구간의 누적 패배와 관계없이 0이다.</summary>
        public int GetRemainingFailureCount(int normalRoundCount)
        {
            return IsInExtra(normalRoundCount) ? 0 : MaxFailureCount - FailureCount;
        }

        /// <summary>지금 이기면 임무가 완수되는 마지막 정규 회차인지 판정한다. 엑스트라에서는 다시 성립하지 않는다.</summary>
        public bool IsLastNormalRound(int normalRoundCount)
        {
            return RoundIndex == normalRoundCount - 1;
        }

        /// <summary>전투에서 이긴 뒤의 단계를 판정한다.</summary>
        public RoundPhase ResolveVictory(int normalRoundCount, bool isExtraEnabled)
        {
            bool hasNextRound = isExtraEnabled || RoundIndex < normalRoundCount - 1;
            return hasNextRound ? RoundPhase.Maintenance : RoundPhase.BattleWin;
        }

        /// <summary>전투에서 진 직후의 단계를 판정한다. 엑스트라는 임무를 완수한 뒤이므로 승리로 끝난다.</summary>
        public RoundPhase ResolveDefeat(int normalRoundCount)
        {
            return IsInExtra(normalRoundCount) ? RoundPhase.BattleWin : RoundPhase.RoundLose;
        }

        /// <summary>패배를 기록한 뒤 재도전할지 전장 패배로 끝낼지 판정한다.</summary>
        /// <exception cref="InvalidOperationException">기록된 패배가 없다. 그대로 정비로 가면 패배한 회차가 승리처럼 오른다.</exception>
        public RoundPhase ResolveRecordedFailure()
        {
            if (!_isRetryPending)
            {
                throw new InvalidOperationException($"기록된 패배가 없어 다음 단계를 정할 수 없다(회차={RoundIndex}, 누적 패배={FailureCount}).");
            }

            return FailureCount >= MaxFailureCount ? RoundPhase.BattleLose : RoundPhase.Maintenance;
        }

        /// <summary>엑스트라 구간이고 전장이 끝나지 않았을 때만 승리를 확정하고 퇴장할 수 있다.</summary>
        public bool CanExitWithVictory(RoundPhase phase, int normalRoundCount)
        {
            bool isBattleOver = phase == RoundPhase.BattleWin || phase == RoundPhase.BattleLose;
            return IsInExtra(normalRoundCount) && !isBattleOver;
        }

        private bool IsInExtra(int normalRoundCount)
        {
            return RoundIndex >= normalRoundCount;
        }
    }
}
