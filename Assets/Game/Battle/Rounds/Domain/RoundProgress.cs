using System;
using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Battle.Rounds.Domain
{
    /// <summary>
    /// 한 전장의 현재 단계, 회차, 시도와 누적 패배를 소유하고 다음 단계를 판정한다.
    /// 단계가 바뀔 때 함께 바뀌는 값은 <see cref="MoveTo"/> 한 번으로 확정한다.
    /// </summary>
    public sealed class RoundProgress
    {
        /// <summary>전장 패배로 끝나는 누적 패배 횟수.</summary>
        public const int MaxFailureCount = 3;

        private const int None = -1;

        private int _normalRoundCount;
        private bool _isExtraEnabled;
        private bool _isMissionCompleted;

        /// <summary>현재 단계. 시작 전에는 정비로 읽히므로 시작 여부는 <see cref="HasStarted"/>로 구분한다.</summary>
        public RoundPhase Phase { get; private set; }

        /// <summary>1부터 세는 현재 회차. 시작 전에는 0이다. 엑스트라는 정규 마지막 회차에 이어서 센다.</summary>
        public int RoundNumber { get; private set; }

        /// <summary>현재 회차에서 1부터 세는 시도. 재도전할 때만 오르고 시작 전에는 0이다.</summary>
        public int AttemptNumber { get; private set; }

        public int FailureCount { get; private set; }

        /// <summary>실제로 이긴 회차 수. 도달했지만 이기지 못한 회차는 세지 않는다.</summary>
        public int ClearedRoundCount { get; private set; }

        public bool HasStarted => RoundNumber > 0;

        /// <summary>정규 회차가 쓰는 라운드 목록의 위치. 시작 전이거나 엑스트라이면 -1이다.</summary>
        public int DefinitionIndex => HasStarted && !IsExtraRound ? RoundNumber - 1 : None;

        /// <summary>엑스트라의 0부터 시작하는 순번. 전장이 끝나도 유지되며 정규 회차이면 -1이다.</summary>
        public int ExtraOrdinal => IsExtraRound ? RoundNumber - _normalRoundCount - 1 : None;

        /// <summary>엑스트라 회차를 진행 중인지 나타낸다. 전장이 끝나면 회차가 그대로여도 false가 된다.</summary>
        public bool IsExtraActive => IsExtraRound && !IsBattleOver;

        /// <summary>더 허용되는 패배 횟수. 엑스트라는 정규 구간의 누적 패배와 관계없이 0이다.</summary>
        public int RemainingFailureCount => IsExtraRound ? 0 : MaxFailureCount - FailureCount;

        /// <summary>마지막 정규 회차를 이겼고 아직 완수를 기록하지 않았는지 나타낸다.</summary>
        public bool CanCompleteMission =>
            !_isMissionCompleted && Phase == RoundPhase.End && RoundNumber == _normalRoundCount;

        private bool IsExtraRound => RoundNumber > _normalRoundCount;

        public bool IsBattleOver => Phase == RoundPhase.BattleWin || Phase == RoundPhase.BattleLose;

        /// <summary>전장 설정을 받아 1회차의 첫 정비를 시작한다.</summary>
        /// <exception cref="InvalidOperationException">이미 시작했다.</exception>
        public void Start(int normalRoundCount, bool isExtraEnabled)
        {
            if (HasStarted)
            {
                throw new InvalidOperationException($"이미 시작한 전장이다(단계={Phase}, 회차={RoundNumber}).");
            }
            if (normalRoundCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(normalRoundCount), normalRoundCount, "정규 라운드는 최소 1개 필요하다.");
            }

            _normalRoundCount = normalRoundCount;
            _isExtraEnabled = isExtraEnabled;
            Phase = RoundPhase.Maintenance;
            RoundNumber = 1;
            AttemptNumber = 1;
        }

        /// <summary>단계를 옮기고 그에 따른 회차, 시도와 패배 수를 함께 확정한다.</summary>
        /// <exception cref="InvalidOperationException">현재 상태에서 갈 수 없는 단계다. 아무 값도 바꾸지 않는다.</exception>
        public void MoveTo(RoundPhase next)
        {
            if (!CanMoveTo(next))
            {
                throw new InvalidOperationException(
                    $"{Phase}에서 {next}(으)로 갈 수 없다(회차={RoundNumber}, 시도={AttemptNumber}, 누적 패배={FailureCount}).");
            }

            if (next == RoundPhase.RoundLose)
            {
                FailureCount++;
            }
            else if (next == RoundPhase.End)
            {
                ClearedRoundCount++;
            }
            else if (next == RoundPhase.Maintenance)
            {
                if (Phase == RoundPhase.RoundLose)
                {
                    AttemptNumber++;
                }
                else
                {
                    RoundNumber++;
                    AttemptNumber = 1;
                }
            }

            Phase = next;
        }

        /// <summary>임무 완수를 기록한다. 한 전장에서 한 번만 성립한다.</summary>
        /// <exception cref="InvalidOperationException">마지막 정규 회차를 이긴 직후가 아니거나 이미 기록했다.</exception>
        public void CompleteMission()
        {
            if (!CanCompleteMission)
            {
                throw new InvalidOperationException($"임무 완수를 기록할 수 없다(단계={Phase}, 회차={RoundNumber}, 완수={_isMissionCompleted}).");
            }

            _isMissionCompleted = true;
        }

        /// <summary>전투에서 이긴 뒤의 단계를 판정한다.</summary>
        public RoundPhase ResolveVictory()
        {
            bool hasNextRound = _isExtraEnabled || RoundNumber < _normalRoundCount;
            return hasNextRound ? RoundPhase.Maintenance : RoundPhase.BattleWin;
        }

        /// <summary>전투에서 진 직후의 단계를 판정한다. 엑스트라는 임무를 완수한 뒤이므로 승리로 끝난다.</summary>
        public RoundPhase ResolveDefeat()
        {
            return IsExtraRound ? RoundPhase.BattleWin : RoundPhase.RoundLose;
        }

        /// <summary>패배를 기록한 뒤 재도전할지 전장 패배로 끝낼지 판정한다.</summary>
        public RoundPhase ResolveRecordedFailure()
        {
            return FailureCount >= MaxFailureCount ? RoundPhase.BattleLose : RoundPhase.Maintenance;
        }

        private bool CanMoveTo(RoundPhase next)
        {
            if (!HasStarted)
            {
                return false;
            }

            // 엑스트라에서는 어느 단계에서든 승리를 확정하고 퇴장할 수 있다.
            if (next == RoundPhase.BattleWin && IsExtraActive)
            {
                return true;
            }

            switch (Phase)
            {
                case RoundPhase.Maintenance:
                    return next == RoundPhase.Ready;
                case RoundPhase.Ready:
                    return next == RoundPhase.Combat;
                case RoundPhase.Combat:
                    return next == RoundPhase.End || next == ResolveDefeat();
                case RoundPhase.End:
                    return next == ResolveVictory();
                case RoundPhase.RoundLose:
                    return next == ResolveRecordedFailure();
                default:
                    return false;
            }
        }
    }
}
