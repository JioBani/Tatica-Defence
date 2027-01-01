using System;
using NUnit.Framework;
using Tatica.Battle.Rounds.Domain;
using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Tests.Editor.Battle.Rounds.Domain
{
    public class RoundProgressTests
    {
        private const int NormalRoundCount = 3;
        private const int LastNormalRound = NormalRoundCount;
        private const int FirstExtraRound = NormalRoundCount + 1;

        private RoundProgress _progress;

        [SetUp]
        public void SetUp()
        {
            _progress = new RoundProgress();
        }

        [Test]
        public void AdvanceToMaintenance_FirstEntry_StartsAtRoundOne()
        {
            Assert.That(_progress.HasStarted, Is.False);
            Assert.That(_progress.RoundNumber, Is.Zero);
            Assert.That(_progress.AttemptNumber, Is.Zero);
            Assert.That(_progress.DefinitionIndex, Is.EqualTo(-1));
            Assert.That(_progress.ExtraOrdinal, Is.EqualTo(-1));

            _progress.Start(NormalRoundCount, false);

            AssertState(RoundPhase.Maintenance, round: 1, attempt: 1, failures: 0);
            Assert.That(_progress.DefinitionIndex, Is.Zero, "1회차는 목록의 첫 라운드를 쓴다.");
            Assert.That(_progress.IsExtraActive, Is.False);
        }

        [Test]
        public void Start_AlreadyStarted_ThrowsAndKeepsState()
        {
            StartAt(2);

            Assert.That(() => _progress.Start(NormalRoundCount, true), Throws.InvalidOperationException);

            AssertState(RoundPhase.Maintenance, round: 2, attempt: 1, failures: 0);
        }

        [Test]
        public void Start_WithoutNormalRound_ThrowsAndStaysUnstarted()
        {
            Assert.That(() => _progress.Start(0, true), Throws.InstanceOf<ArgumentOutOfRangeException>());

            Assert.That(_progress.HasStarted, Is.False);
        }

        [Test]
        public void AdvanceToMaintenance_AfterFailure_KeepsRoundOnce()
        {
            StartAt(1);

            LoseRound();
            AssertState(RoundPhase.RoundLose, round: 1, attempt: 1, failures: 1);

            _progress.MoveTo(RoundPhase.Maintenance);
            AssertState(RoundPhase.Maintenance, round: 1, attempt: 2, failures: 1);

            WinRound();
            _progress.MoveTo(RoundPhase.Maintenance);
            AssertState(RoundPhase.Maintenance, round: 2, attempt: 1, failures: 1);
        }

        [TestCase(1, RoundPhase.Maintenance, 2)]
        [TestCase(2, RoundPhase.Maintenance, 1)]
        [TestCase(3, RoundPhase.BattleLose, 0)]
        public void ResolveRecordedFailure_FailureCount_EndsAtLimit(
            int failures, RoundPhase expectedPhase, int expectedRemaining)
        {
            StartAt(1);
            LoseRound();
            for (int failure = 1; failure < failures; failure++)
            {
                _progress.MoveTo(RoundPhase.Maintenance);
                LoseRound();
            }

            Assert.That(_progress.ResolveRecordedFailure(), Is.EqualTo(expectedPhase));
            Assert.That(_progress.RemainingFailureCount, Is.EqualTo(expectedRemaining));
        }

        [TestCase(1, false, RoundPhase.Maintenance)]
        [TestCase(1, true, RoundPhase.Maintenance)]
        [TestCase(NormalRoundCount - 1, false, RoundPhase.Maintenance)]
        [TestCase(LastNormalRound, false, RoundPhase.BattleWin)]
        [TestCase(LastNormalRound, true, RoundPhase.Maintenance)]
        [TestCase(FirstExtraRound, true, RoundPhase.Maintenance)]
        public void ResolveVictory_RoundAndExtraSetting_DecidesContinuation(
            int round, bool isExtraEnabled, RoundPhase expected)
        {
            StartAt(round, isExtraEnabled);
            WinRound();

            Assert.That(_progress.ResolveVictory(), Is.EqualTo(expected));
        }

        [TestCase(1, false)]
        [TestCase(NormalRoundCount - 1, false)]
        [TestCase(LastNormalRound, true)]
        [TestCase(FirstExtraRound, false)]
        public void CanCompleteMission_Win_OnlyAtLastNormalRound(int round, bool expected)
        {
            StartAt(round);
            Assert.That(_progress.CanCompleteMission, Is.False, "이기기 전에는 완수하지 않는다.");

            WinRound();

            Assert.That(_progress.CanCompleteMission, Is.EqualTo(expected));
        }

        [Test]
        public void CompleteMission_Repeated_ThrowsAfterFirst()
        {
            StartAt(LastNormalRound);
            Assert.That(() => _progress.CompleteMission(), Throws.InvalidOperationException);
            WinRound();

            _progress.CompleteMission();

            Assert.That(_progress.CanCompleteMission, Is.False);
            Assert.That(() => _progress.CompleteMission(), Throws.InvalidOperationException);
        }

        [Test]
        public void CanCompleteMission_LastRoundLost_IsFalse()
        {
            StartAt(LastNormalRound);
            LoseRound();

            Assert.That(_progress.CanCompleteMission, Is.False);
        }

        [Test]
        public void ClearedRoundCount_LossAndRetry_CountsOnlyWins()
        {
            StartAt(2);
            Assert.That(_progress.ClearedRoundCount, Is.EqualTo(1), "도달한 회차는 이기기 전까지 세지 않는다.");

            LoseRound();
            _progress.MoveTo(RoundPhase.Maintenance);
            Assert.That(_progress.ClearedRoundCount, Is.EqualTo(1));

            WinRound();
            Assert.That(_progress.ClearedRoundCount, Is.EqualTo(2), "End에 들어갈 때 승리를 기록한다.");
        }

        [TestCase(1)]
        [TestCase(5)]
        public void DefinitionIndex_NormalRounds_UsesEveryPositionOnce(int normalRoundCount)
        {
            _progress.Start(normalRoundCount, false);

            for (int position = 0; position < normalRoundCount; position++)
            {
                Assert.That(_progress.RoundNumber, Is.EqualTo(position + 1));
                Assert.That(_progress.DefinitionIndex, Is.EqualTo(position));

                WinRound();
                _progress.MoveTo(_progress.ResolveVictory());
            }

            Assert.That(_progress.Phase, Is.EqualTo(RoundPhase.BattleWin));
            Assert.That(_progress.RoundNumber, Is.EqualTo(normalRoundCount), "승리로 끝나면 마지막 회차를 유지한다.");
        }

        [TestCase(LastNormalRound, -1, false)]
        [TestCase(FirstExtraRound, 0, true)]
        [TestCase(FirstExtraRound + 1, 1, true)]
        public void GetExtraOrdinal_Round_CountsFromFirstExtra(int round, int expectedOrdinal, bool expectedActive)
        {
            StartAt(round);

            Assert.That(_progress.ExtraOrdinal, Is.EqualTo(expectedOrdinal));
            Assert.That(_progress.IsExtraActive, Is.EqualTo(expectedActive));
            Assert.That(_progress.DefinitionIndex, Is.EqualTo(expectedActive ? -1 : round - 1));
        }

        [Test]
        public void GetRemainingFailureCount_ExtraAfterFailure_IsZeroWithoutChangingFailures()
        {
            StartAt(1);
            LoseRound();
            _progress.MoveTo(RoundPhase.Maintenance);
            AdvanceTo(FirstExtraRound);

            Assert.That(_progress.RemainingFailureCount, Is.Zero);
            Assert.That(_progress.FailureCount, Is.EqualTo(1));
        }

        [TestCase(LastNormalRound, RoundPhase.RoundLose)]
        [TestCase(FirstExtraRound, RoundPhase.BattleWin)]
        public void ResolveDefeat_Round_EndsExtraAsVictory(int round, RoundPhase expected)
        {
            StartAt(round);

            Assert.That(_progress.ResolveDefeat(), Is.EqualTo(expected));
        }

        [TestCase(RoundPhase.Maintenance)]
        [TestCase(RoundPhase.Ready)]
        [TestCase(RoundPhase.Combat)]
        [TestCase(RoundPhase.End)]
        public void MoveTo_BattleWinDuringExtra_KeepsRoundAndOrdinal(RoundPhase exitPhase)
        {
            StartAt(FirstExtraRound);
            MoveThrough(exitPhase);

            _progress.MoveTo(RoundPhase.BattleWin);

            AssertState(RoundPhase.BattleWin, FirstExtraRound, attempt: 1, failures: 0);
            Assert.That(_progress.IsExtraActive, Is.False);
            Assert.That(_progress.ExtraOrdinal, Is.Zero);
            Assert.That(() => _progress.MoveTo(RoundPhase.BattleWin), Throws.InvalidOperationException, "끝난 전장은 다시 끝낼 수 없다.");
        }

        [TestCase(RoundPhase.Maintenance)]
        [TestCase(RoundPhase.Ready)]
        [TestCase(RoundPhase.Combat)]
        [TestCase(RoundPhase.End)]
        public void MoveTo_BattleWinBeforeExtra_ThrowsAndKeepsState(RoundPhase phase)
        {
            StartAt(LastNormalRound);
            MoveThrough(phase);

            Assert.That(() => _progress.MoveTo(RoundPhase.BattleWin), Throws.InvalidOperationException);

            AssertState(phase, LastNormalRound, attempt: 1, failures: 0);
        }

        [Test]
        public void MoveTo_UnreachablePhase_ThrowsAndKeepsState()
        {
            Assert.That(() => _progress.MoveTo(RoundPhase.Ready), Throws.InvalidOperationException, "시작 전에는 옮길 수 없다.");

            StartAt(1);
            Assert.That(() => _progress.MoveTo(RoundPhase.Maintenance), Throws.InvalidOperationException, "정비를 반복해 회차를 올릴 수 없다.");
            Assert.That(() => _progress.MoveTo(RoundPhase.RoundLose), Throws.InvalidOperationException, "전투 밖에서는 패배를 기록할 수 없다.");
            AssertState(RoundPhase.Maintenance, round: 1, attempt: 1, failures: 0);

            LoseRound();
            Assert.That(() => _progress.MoveTo(RoundPhase.RoundLose), Throws.InvalidOperationException, "같은 패배를 두 번 기록할 수 없다.");
            Assert.That(() => _progress.MoveTo(RoundPhase.BattleLose), Throws.InvalidOperationException, "기회가 남으면 전장 패배로 끝낼 수 없다.");
            AssertState(RoundPhase.RoundLose, round: 1, attempt: 1, failures: 1);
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

        private void StartAt(int round, bool isExtraEnabled = true)
        {
            _progress.Start(NormalRoundCount, isExtraEnabled);
            AdvanceTo(round);
        }

        private void AdvanceTo(int round)
        {
            while (_progress.RoundNumber < round)
            {
                int previous = _progress.RoundNumber;
                WinRound();
                _progress.MoveTo(RoundPhase.Maintenance);
                Assert.That(_progress.RoundNumber, Is.EqualTo(previous + 1));
            }
        }

        /// <summary>정비에서 승리 경로를 따라 지정한 단계까지 옮긴다.</summary>
        private void MoveThrough(RoundPhase last)
        {
            for (RoundPhase phase = RoundPhase.Ready; phase <= last; phase++)
            {
                _progress.MoveTo(phase);
            }
        }

        private void WinRound()
        {
            MoveThrough(RoundPhase.End);
        }

        private void LoseRound()
        {
            MoveThrough(RoundPhase.Combat);
            _progress.MoveTo(RoundPhase.RoundLose);
        }

        private void AssertState(RoundPhase phase, int round, int attempt, int failures)
        {
            Assert.That(_progress.Phase, Is.EqualTo(phase));
            Assert.That(_progress.RoundNumber, Is.EqualTo(round), "회차");
            Assert.That(_progress.AttemptNumber, Is.EqualTo(attempt), "시도");
            Assert.That(_progress.FailureCount, Is.EqualTo(failures), "누적 패배");
        }
    }
}
