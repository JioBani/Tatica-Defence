using NUnit.Framework;
using Tatica.Battle.Rounds.Domain;
using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Tests.Editor.Battle.Rounds.Domain
{
    public class RoundProgressTests
    {
        private const int NormalRoundCount = 3;
        private const int LastNormalRound = NormalRoundCount - 1;

        private RoundProgress _progress;

        [SetUp]
        public void SetUp()
        {
            _progress = new RoundProgress();
        }

        [Test]
        public void AdvanceToMaintenance_FirstEntry_StartsAtRoundOne()
        {
            Assert.That(_progress.RoundIndex, Is.Zero);

            AdvanceTo(1);

            Assert.That(_progress.RoundIndex, Is.EqualTo(1));
            Assert.That(_progress.FailureCount, Is.Zero);
            Assert.That(_progress.IsExtraActive, Is.False);
        }

        [Test]
        public void AdvanceToMaintenance_AfterFailure_KeepsRoundOnce()
        {
            AdvanceTo(1);
            _progress.RecordFailure();

            _progress.AdvanceToMaintenance(NormalRoundCount);
            Assert.That(_progress.RoundIndex, Is.EqualTo(1), "재도전은 같은 회차다.");

            _progress.AdvanceToMaintenance(NormalRoundCount);
            Assert.That(_progress.RoundIndex, Is.EqualTo(2), "재도전 예약은 한 번만 쓰인다.");
            Assert.That(_progress.FailureCount, Is.EqualTo(1), "다음 회차로 가도 누적 패배는 남는다.");
        }

        [Test]
        public void ResetFailures_PendingRetry_KeepsRoundAndRetry()
        {
            AdvanceTo(2);
            _progress.RecordFailure();

            _progress.ResetFailures();
            _progress.AdvanceToMaintenance(NormalRoundCount);

            Assert.That(_progress.FailureCount, Is.Zero);
            Assert.That(_progress.RoundIndex, Is.EqualTo(2));
        }

        [TestCase(1, RoundPhase.Maintenance, 2)]
        [TestCase(2, RoundPhase.Maintenance, 1)]
        [TestCase(3, RoundPhase.BattleLose, 0)]
        public void ResolveRecordedFailure_FailureCount_EndsAtLimit(
            int failures, RoundPhase expectedPhase, int expectedRemaining)
        {
            AdvanceTo(1);
            for (int failure = 0; failure < failures; failure++)
            {
                _progress.RecordFailure();
            }

            Assert.That(_progress.ResolveRecordedFailure(), Is.EqualTo(expectedPhase));
            Assert.That(_progress.GetRemainingFailureCount(NormalRoundCount), Is.EqualTo(expectedRemaining));
        }

        [Test]
        public void ResolveRecordedFailure_WithoutPendingFailure_ThrowsAndKeepsRound()
        {
            AdvanceTo(1);
            Assert.That(() => _progress.ResolveRecordedFailure(), Throws.InvalidOperationException);

            _progress.RecordFailure();
            _progress.AdvanceToMaintenance(NormalRoundCount);

            Assert.That(() => _progress.ResolveRecordedFailure(), Throws.InvalidOperationException,
                "이미 재도전에 쓴 기록으로 다시 판정할 수 없다.");
            Assert.That(_progress.RoundIndex, Is.EqualTo(1));
            Assert.That(_progress.FailureCount, Is.EqualTo(1));
        }

        [TestCase(1, false, RoundPhase.Maintenance)]
        [TestCase(1, true, RoundPhase.Maintenance)]
        [TestCase(LastNormalRound, false, RoundPhase.BattleWin)]
        [TestCase(LastNormalRound, true, RoundPhase.Maintenance)]
        [TestCase(NormalRoundCount, true, RoundPhase.Maintenance)]
        [TestCase(NormalRoundCount, false, RoundPhase.BattleWin)]
        public void ResolveVictory_RoundAndExtraSetting_DecidesContinuation(
            int round, bool isExtraEnabled, RoundPhase expected)
        {
            AdvanceTo(round);

            Assert.That(_progress.ResolveVictory(NormalRoundCount, isExtraEnabled), Is.EqualTo(expected));
        }

        [TestCase(1, false)]
        [TestCase(LastNormalRound, true)]
        [TestCase(NormalRoundCount, false)]
        public void IsLastNormalRound_Round_MatchesOnlyFinalArrayPosition(int round, bool expected)
        {
            AdvanceTo(round);

            Assert.That(_progress.IsLastNormalRound(NormalRoundCount), Is.EqualTo(expected));
        }

        [Test]
        public void IsLastNormalRound_FiveRoundBattlefield_EndsAtFour()
        {
            // 현재 전장은 배열 위치 0을 건너뛰고 위치 4에서 끝난다. 이 동작은 별도 결정 전까지 유지한다.
            const int battlefieldRounds = 5;
            for (int round = 1; round <= 4; round++)
            {
                _progress.AdvanceToMaintenance(battlefieldRounds);
            }

            Assert.That(_progress.RoundIndex, Is.EqualTo(4));
            Assert.That(_progress.IsLastNormalRound(battlefieldRounds), Is.True);
            Assert.That(_progress.ResolveVictory(battlefieldRounds, false), Is.EqualTo(RoundPhase.BattleWin));
        }

        [TestCase(LastNormalRound, -1, false)]
        [TestCase(NormalRoundCount, 0, true)]
        [TestCase(NormalRoundCount + 1, 1, true)]
        public void GetExtraOrdinal_Round_CountsFromFirstExtra(int round, int expectedOrdinal, bool expectedActive)
        {
            AdvanceTo(round);

            Assert.That(_progress.GetExtraOrdinal(NormalRoundCount), Is.EqualTo(expectedOrdinal));
            Assert.That(_progress.IsExtraActive, Is.EqualTo(expectedActive));
        }

        [Test]
        public void GetRemainingFailureCount_ExtraAfterFailure_IsZeroWithoutChangingFailures()
        {
            AdvanceTo(1);
            _progress.RecordFailure();
            _progress.AdvanceToMaintenance(NormalRoundCount);
            AdvanceTo(NormalRoundCount);

            Assert.That(_progress.GetRemainingFailureCount(NormalRoundCount), Is.Zero);
            Assert.That(_progress.FailureCount, Is.EqualTo(1));
        }

        [TestCase(LastNormalRound, RoundPhase.RoundLose)]
        [TestCase(NormalRoundCount, RoundPhase.BattleWin)]
        public void ResolveDefeat_Round_EndsExtraAsVictory(int round, RoundPhase expected)
        {
            AdvanceTo(round);

            Assert.That(_progress.ResolveDefeat(NormalRoundCount), Is.EqualTo(expected));
        }

        [Test]
        public void CanExitWithVictory_NormalRound_Rejects([Values] RoundPhase phase)
        {
            AdvanceTo(LastNormalRound);

            Assert.That(_progress.CanExitWithVictory(phase, NormalRoundCount), Is.False);
        }

        [TestCase(RoundPhase.Maintenance, true)]
        [TestCase(RoundPhase.Ready, true)]
        [TestCase(RoundPhase.Combat, true)]
        [TestCase(RoundPhase.End, true)]
        [TestCase(RoundPhase.RoundLose, true)]
        [TestCase(RoundPhase.BattleWin, false)]
        [TestCase(RoundPhase.BattleLose, false)]
        public void CanExitWithVictory_ExtraRound_RejectsOnlyFinishedBattle(RoundPhase phase, bool expected)
        {
            AdvanceTo(NormalRoundCount);

            Assert.That(_progress.CanExitWithVictory(phase, NormalRoundCount), Is.EqualTo(expected));
        }

        [Test]
        public void DeactivateExtra_ExtraRound_KeepsRoundAndOrdinal()
        {
            AdvanceTo(NormalRoundCount);

            _progress.DeactivateExtra();

            Assert.That(_progress.IsExtraActive, Is.False);
            Assert.That(_progress.RoundIndex, Is.EqualTo(NormalRoundCount));
            Assert.That(_progress.GetExtraOrdinal(NormalRoundCount), Is.Zero);
        }

        [TestCase(RoundPhase.Maintenance, 0)]
        [TestCase(RoundPhase.Ready, 1)]
        [TestCase(RoundPhase.Combat, 2)]
        [TestCase(RoundPhase.End, 3)]
        [TestCase(RoundPhase.RoundLose, 4)]
        [TestCase(RoundPhase.BattleWin, 5)]
        [TestCase(RoundPhase.BattleLose, 6)]
        public void RoundPhase_SerializedNumber_IsUnchanged(RoundPhase phase, int expected)
        {
            Assert.That((int)phase, Is.EqualTo(expected));
        }

        private void AdvanceTo(int round)
        {
            while (_progress.RoundIndex < round)
            {
                int previous = _progress.RoundIndex;
                _progress.AdvanceToMaintenance(NormalRoundCount);
                Assert.That(_progress.RoundIndex, Is.EqualTo(previous + 1));
            }
        }
    }
}
