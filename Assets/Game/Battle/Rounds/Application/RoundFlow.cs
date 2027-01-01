using System;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain;
using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Battle.Rounds.Application
{
    /// <summary>라운드 판정을 호출하고 상태 변경, 단계 전환과 통지의 순서를 정한다.</summary>
    public sealed class RoundFlow : IRoundDriver
    {
        /// <summary>전장 패배로 끝나는 누적 패배 횟수.</summary>
        public const int MaxFailureCount = RoundProgress.MaxFailureCount;

        private readonly RoundProgress _progress = new RoundProgress();
        private readonly IRoundHost _host;
        private readonly RoundValue<int> _failureCount;
        private readonly RoundValue<bool> _isExtraActive;

        public RoundFlow(IRoundHost host)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _failureCount = new RoundValue<int>(() => _progress.FailureCount);
            _isExtraActive = new RoundValue<bool>(() => _progress.IsExtraActive);
        }

        public int RoundIndex => _progress.RoundIndex;

        public int ExtraOrdinal => _progress.GetExtraOrdinal(_host.NormalRoundCount);

        public int RemainingFailureCount => _progress.GetRemainingFailureCount(_host.NormalRoundCount);

        public IRoundValue<int> FailureCount => _failureCount;

        public IRoundValue<bool> IsExtraActive => _isExtraActive;

        public void ResetRecords()
        {
            int previousFailures = _progress.FailureCount;
            _progress.ResetFailures();
            _failureCount.NotifyIfChanged(previousFailures);

            DeactivateExtra();
        }

        public void Start()
        {
            AdvanceToMaintenance();
            _host.StartPhase(RoundPhase.Maintenance);
        }

        public void RequestReady()
        {
            if (_host.CurrentPhase == RoundPhase.Maintenance)
            {
                _host.ChangePhase(RoundPhase.Ready);
            }
        }

        public void CompleteReady()
        {
            if (_host.CurrentPhase == RoundPhase.Ready)
            {
                _host.ChangePhase(RoundPhase.Combat);
            }
        }

        public void WinCombat()
        {
            if (_host.CurrentPhase == RoundPhase.Combat)
            {
                _host.ChangePhase(RoundPhase.End);
            }
        }

        public void LoseCombat()
        {
            if (_host.CurrentPhase == RoundPhase.Combat)
            {
                _host.ChangePhase(_progress.ResolveDefeat(_host.NormalRoundCount));
            }
        }

        public void CompleteVictory()
        {
            if (_host.CurrentPhase != RoundPhase.End)
            {
                return;
            }

            int normalRoundCount = _host.NormalRoundCount;
            RoundPhase next = _progress.ResolveVictory(normalRoundCount, _host.IsExtraEnabled);

            // 완수 통지를 받는 쪽은 방금 이긴 회차를 읽어야 하므로 회차를 올리기 전에 알린다.
            if (_progress.IsLastNormalRound(normalRoundCount))
            {
                _host.PublishMissionCompleted();
            }

            MoveOn(next);
        }

        public void CompleteDefeat()
        {
            if (_host.CurrentPhase == RoundPhase.RoundLose)
            {
                MoveOn(_progress.ResolveRecordedFailure());
            }
        }

        public bool TryExitWithVictory()
        {
            if (!_progress.CanExitWithVictory(_host.CurrentPhase, _host.NormalRoundCount))
            {
                return false;
            }

            _host.ChangePhase(RoundPhase.BattleWin);
            return true;
        }

        public void HandlePhaseEntered(RoundPhase phase)
        {
            switch (phase)
            {
                case RoundPhase.RoundLose:
                    int previousFailures = _progress.FailureCount;
                    _progress.RecordFailure();
                    _failureCount.NotifyIfChanged(previousFailures);
                    break;

                case RoundPhase.BattleWin:
                    // 종료 통지를 받는 화면이 엑스트라 진행 중으로 읽지 않도록 표시를 먼저 내린다.
                    DeactivateExtra();
                    _host.PublishBattleWon();
                    break;

                case RoundPhase.BattleLose:
                    DeactivateExtra();
                    _host.PublishBattleLost();
                    break;
            }
        }

        private void MoveOn(RoundPhase next)
        {
            // 단계 통지를 받는 수입·미리보기·카운터가 곧 진행할 회차를 읽도록 회차를 먼저 확정한다.
            if (next == RoundPhase.Maintenance)
            {
                AdvanceToMaintenance();
            }

            _host.ChangePhase(next);
        }

        private void AdvanceToMaintenance()
        {
            bool wasExtraActive = _progress.IsExtraActive;
            _progress.AdvanceToMaintenance(_host.NormalRoundCount);
            _isExtraActive.NotifyIfChanged(wasExtraActive);
        }

        private void DeactivateExtra()
        {
            bool wasExtraActive = _progress.IsExtraActive;
            _progress.DeactivateExtra();
            _isExtraActive.NotifyIfChanged(wasExtraActive);
        }
    }
}
