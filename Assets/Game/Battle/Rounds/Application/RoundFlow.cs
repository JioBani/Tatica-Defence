using System;
using System.Collections.Generic;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain;
using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Battle.Rounds.Application
{
    /// <summary>
    /// 라운드 입력을 판정하고 단계 전환의 순서를 정한다. 임무 보상과 전장 결과를 확정해 전장이 사라질 때까지 보관한다.
    /// Exit는 이전 상태를, 값 변경 통지와 Enter는 모두 확정된 새 상태를 읽는다.
    /// 전투 결과와 대기 완료를 아는 연결부만 이 타입을 보유하고, 다른 기능에는 IRoundStatus와 IRoundFlow만 제공한다.
    /// </summary>
    public sealed class RoundFlow : IRoundControl
    {
        private readonly RoundProgress _progress = new RoundProgress();
        private readonly IRoundHost _host;
        private readonly BattlePhaseSequence _sequence;
        private readonly RoundValue<int> _failureCount;
        private readonly RoundValue<bool> _isExtraActive;

        /// <summary>실행할 요청. 통지 중에 들어온 요청은 현재 처리가 끝난 뒤 들어온 순서대로 실행한다.</summary>
        private readonly Queue<Action> _requests = new Queue<Action>();

        private bool _isProcessing;
        private BattleReward? _confirmedReward;

        /// <summary>
        /// 페이즈가 바뀔 때 움직일 기능을 받는다. 화면이 바뀐 상태를 읽도록 host에 알리기 전에 부른다.
        /// 부르는 순서는 BattlePhaseSequence가 정한다.
        /// </summary>
        public RoundFlow(
            IRoundHost host, IMaintenanceStep summonTerminal, IMaintenanceStep fusion, ICombatStep synergies, ICombatStep wave)
        {
            _host = host ?? throw new ArgumentNullException(nameof(host));
            _sequence = new BattlePhaseSequence(summonTerminal, fusion, synergies, wave);
            _failureCount = new RoundValue<int>(() => _progress.FailureCount);
            _isExtraActive = new RoundValue<bool>(() => _progress.IsExtraActive);
        }

        public RoundPhase CurrentPhase => _progress.Phase;

        public int RoundNumber => _progress.RoundNumber;

        public int AttemptNumber => _progress.AttemptNumber;

        public BattleAttempt CurrentBattle => CurrentPhase == RoundPhase.Combat
            ? new BattleAttempt(RoundNumber, AttemptNumber)
            : BattleAttempt.None;

        public int ExtraOrdinal => _progress.ExtraOrdinal;

        public int RemainingFailureCount => _progress.RemainingFailureCount;

        public IRoundValue<int> FailureCount => _failureCount;

        public IRoundValue<bool> IsExtraActive => _isExtraActive;

        public BattleResult Result { get; private set; }

        public bool HasStarted => _progress.HasStarted;

        /// <inheritdoc/>
        public int DefinitionIndex => _progress.DefinitionIndex;

        /// <inheritdoc/>
        public bool TryStart(int normalRoundCount, bool isExtraEnabled)
        {
            if (_progress.HasStarted)
            {
                return false;
            }

            Process(() =>
            {
                _progress.Start(normalRoundCount, isExtraEnabled);
                EnterPhase();
            });
            return true;
        }

        public void RequestReady()
        {
            RequestMove(RoundPhase.Maintenance, () => RoundPhase.Ready);
        }

        /// <inheritdoc/>
        public void CompleteReady()
        {
            RequestMove(RoundPhase.Ready, () => RoundPhase.Combat);
        }

        public void WinCombat()
        {
            RequestMove(RoundPhase.Combat, () => RoundPhase.End);
        }

        public void LoseCombat()
        {
            RequestMove(RoundPhase.Combat, _progress.ResolveDefeat);
        }

        /// <inheritdoc/>
        public void CompleteVictory()
        {
            RequestMove(RoundPhase.End, _progress.ResolveVictory);
        }

        /// <inheritdoc/>
        public void CompleteDefeat()
        {
            RequestMove(RoundPhase.RoundLose, _progress.ResolveRecordedFailure);
        }

        public bool TryExitWithVictory()
        {
            if (!_progress.IsExtraActive)
            {
                return false;
            }

            // 퇴장은 어느 단계에서든 유효하므로 차례가 왔을 때 전장이 끝나지 않았는지만 다시 확인한다.
            Process(() =>
            {
                if (_progress.IsExtraActive)
                {
                    MoveTo(RoundPhase.BattleWin);
                }
            });
            return true;
        }

        /// <summary>
        /// 기대한 단계에서 들어온 요청만 받는다. 차례를 기다리는 동안 단계, 회차나 시도가 바뀌었으면 실행하지 않는다.
        /// 이전 단계의 Exit에서 들어온 중복·늦은 완료가 다음 단계나 시도를 끝내지 않게 하기 위해서다.
        /// </summary>
        private void RequestMove(RoundPhase expected, Func<RoundPhase> resolveNext)
        {
            if (!_progress.HasStarted || _progress.Phase != expected)
            {
                return;
            }

            int roundNumber = _progress.RoundNumber;
            int attemptNumber = _progress.AttemptNumber;
            Process(() =>
            {
                if (_progress.Phase == expected
                    && _progress.RoundNumber == roundNumber
                    && _progress.AttemptNumber == attemptNumber)
                {
                    MoveTo(resolveNext());
                }
            });
        }

        private void Process(Action request)
        {
            _requests.Enqueue(request);
            if (_isProcessing)
            {
                return;
            }

            _isProcessing = true;
            try
            {
                while (_requests.Count > 0)
                {
                    _requests.Dequeue()();
                }
            }
            finally
            {
                // 통지가 예외로 끊겨도 남은 요청은 버리지 않는다. 다음 요청과 함께 현재 상태를 다시 확인하고 실행한다.
                _isProcessing = false;
            }
        }

        private void MoveTo(RoundPhase next)
        {
            if (_progress.CanCompleteMission)
            {
                CompleteMission();
            }

            int previousFailures = _progress.FailureCount;
            bool wasExtraActive = _progress.IsExtraActive;

            _sequence.Exit(_progress.Phase);
            _host.NotifyPhaseExited(_progress.Phase);
            _progress.MoveTo(next);
            if (_progress.IsBattleOver)
            {
                Result = CreateResult();
            }

            _failureCount.NotifyIfChanged(previousFailures);
            _isExtraActive.NotifyIfChanged(wasExtraActive);
            EnterPhase();
            if (Result != null)
            {
                PublishResult();
            }
        }

        private void EnterPhase()
        {
            _sequence.Enter(_progress.Phase, _progress.RoundNumber);
            _host.NotifyPhaseEntered(_progress.Phase);
        }

        /// <summary>보상을 확정하고 임무 완수를 알린다. 받는 쪽이 방금 이긴 회차를 읽도록 회차를 올리기 전에 호출한다.</summary>
        private void CompleteMission()
        {
            // 보상을 읽지 못하면 완수를 기록하지 않는다.
            BattleReward reward = _host.ReadReward();
            _progress.CompleteMission();
            _confirmedReward = reward;
            _host.PublishMissionCompleted(reward);
        }

        private BattleResult CreateResult()
        {
            if (_progress.Phase == RoundPhase.BattleLose)
            {
                return BattleResult.Lose(_progress.RoundNumber, _progress.ClearedRoundCount);
            }
            if (!_confirmedReward.HasValue)
            {
                throw new InvalidOperationException("임무를 완수하지 않고 전장 승리에 도달했다.");
            }

            return BattleResult.Win(
                _progress.RoundNumber, _progress.ClearedRoundCount, _progress.ExtraOrdinal, _confirmedReward.Value);
        }

        private void PublishResult()
        {
            if (Result.IsVictory)
            {
                _host.PublishBattleWon();
            }
            else
            {
                _host.PublishBattleLost();
            }
        }
    }
}
