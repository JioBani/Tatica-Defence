using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tatica.Battle.Rounds.Application;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Tests.Editor.Battle.Rounds
{
    /// <summary>통지 중 요청의 처리 순서와 전장 결과의 확정 내용을 검증한다.</summary>
    public class RoundFlowTests
    {
        private const int NormalRoundCount = 2;
        private const int MaxFailureCount = 3;
        private const int RewardMana = 70;
        private const int RewardExperience = 30;

        private FakeHost _host;
        private RoundFlow _flow;

        [SetUp]
        public void SetUp()
        {
            _host = new FakeHost { Reward = new BattleReward(RewardMana, RewardExperience) };
            _flow = new RoundFlow(_host, new FakePhaseSteps());
        }

        [Test]
        public void PhaseSteps_WholeRound_RunInOrderBeforeEachNotification()
        {
            _flow = new RoundFlow(_host, new FakePhaseSteps(_host.Trace));

            _flow.TryStart(NormalRoundCount, false);
            WinRound();

            Assert.That(_host.Trace, Is.EqualTo(new[]
            {
                "OpenSummonTerminal 1", "ResumeFusion", "Enter Maintenance",
                "CloseSummonTerminal", "PauseFusion", "Exit Maintenance",
                "Enter Ready", "Exit Ready",
                "LockSynergies", "StartWave", "Enter Combat",
                "ClearWave", "UnlockSynergies", "Exit Combat",
                "Enter End", "Exit End",
                "OpenSummonTerminal 2", "ResumeFusion", "Enter Maintenance",
            }));
        }

        [Test]
        public void PhaseSteps_RetryAfterLoss_OpensSameRound()
        {
            _flow = new RoundFlow(_host, new FakePhaseSteps(_host.Trace));
            _flow.TryStart(NormalRoundCount, false);
            LoseCombat();
            _host.Trace.Clear();

            _flow.CompleteDefeat();

            Assert.That(_host.Trace, Is.EqualTo(new[]
            {
                "Exit RoundLose", "OpenSummonTerminal 1", "ResumeFusion", "Enter Maintenance",
            }));
        }

        [Test]
        public void WinCombat_DuringCombatEnter_RunsAfterNotification()
        {
            _flow.TryStart(NormalRoundCount, false);
            _flow.RequestReady();
            _host.Trace.Clear();
            _host.Entered = phase =>
            {
                if (phase == RoundPhase.Combat)
                {
                    _flow.WinCombat();
                    Assert.That(_flow.CurrentPhase, Is.EqualTo(RoundPhase.Combat), "통지 중에는 상태가 바뀌지 않는다.");
                }
            };

            _flow.CompleteReady();

            Assert.That(_host.Trace, Is.EqualTo(new[] { "Exit Ready", "Enter Combat", "Exit Combat", "Enter End" }));
        }

        [Test]
        public void CombatResult_RepeatedDuringCombatExit_IsInvalidated()
        {
            _flow.TryStart(NormalRoundCount, false);
            _flow.RequestReady();
            _flow.CompleteReady();
            _host.Exited = phase =>
            {
                if (phase == RoundPhase.Combat)
                {
                    _flow.WinCombat();
                    _flow.LoseCombat();
                }
            };

            _flow.LoseCombat();

            Assert.That(_flow.CurrentPhase, Is.EqualTo(RoundPhase.RoundLose));
            Assert.That(_flow.FailureCount.Value, Is.EqualTo(1));
        }

        [Test]
        public void CurrentBattle_RetryAndNextRound_DiffersEachCombat()
        {
            Assert.That(_flow.CurrentBattle, Is.EqualTo(BattleAttempt.None));
            _flow.TryStart(NormalRoundCount, false);
            Assert.That(_flow.CurrentBattle.IsActive, Is.False, "정비는 전투가 아니다.");

            _flow.RequestReady();
            _flow.CompleteReady();
            BattleAttempt first = _flow.CurrentBattle;
            _flow.LoseCombat();
            Assert.That(_flow.CurrentBattle.IsActive, Is.False, "승패가 정해지면 전투가 끝난다.");
            _flow.CompleteDefeat();
            _flow.RequestReady();
            _flow.CompleteReady();
            BattleAttempt retry = _flow.CurrentBattle;

            Assert.That(first, Is.EqualTo(new BattleAttempt(1, 1)));
            Assert.That(retry, Is.EqualTo(new BattleAttempt(1, 2)));
            Assert.That(retry, Is.Not.EqualTo(first));
        }

        [Test]
        public void TryExitWithVictory_RepeatedDuringBattleEnd_PublishesOnce()
        {
            StartExtra();
            _host.Exited = _ => Assert.That(_flow.TryExitWithVictory(), Is.True, "확정 전의 요청은 접수한다.");
            _host.Entered = _ => Assert.That(_flow.TryExitWithVictory(), Is.False, "끝난 전장은 거절한다.");

            Assert.That(_flow.TryExitWithVictory(), Is.True);

            Assert.That(_host.WonCount, Is.EqualTo(1));
        }

        [Test]
        public void CompleteVictory_MissingReward_ThrowsBeforeExitAndCanRetry()
        {
            _flow.TryStart(1, false);
            WinCombat();
            _host.Reward = null;
            _host.Trace.Clear();

            Assert.That(() => _flow.CompleteVictory(), Throws.InvalidOperationException);

            Assert.That(_host.Trace, Is.Empty);
            Assert.That(_flow.CurrentPhase, Is.EqualTo(RoundPhase.End));
            Assert.That(_flow.Result, Is.Null);

            _host.Reward = new BattleReward(RewardMana, RewardExperience);
            _flow.CompleteVictory();
            Assert.That(_host.Missions.Count, Is.EqualTo(1), "실패한 확정은 완수로 남지 않는다.");
            AssertVictory(roundNumber: 1, clearedRoundCount: 1, extraOrdinal: -1);
        }

        [Test]
        public void Result_LastNormalWin_IsReadyBeforeEnterNotification()
        {
            _flow.TryStart(NormalRoundCount, false);
            WinRound();
            _host.Entered = phase =>
            {
                if (phase == RoundPhase.BattleWin)
                {
                    Assert.That(_flow.Result, Is.Not.Null, "결과를 먼저 확정하고 알린다.");
                }
            };
            Assert.That(_flow.Result, Is.Null);

            WinRound();

            AssertVictory(roundNumber: 2, clearedRoundCount: 2, extraOrdinal: -1);
            Assert.That(_host.WonCount, Is.EqualTo(1));
        }

        [Test]
        public void Result_ThirdLoss_HasNoReward()
        {
            _flow.TryStart(NormalRoundCount, false);
            WinRound();
            for (int loss = 0; loss < MaxFailureCount; loss++)
            {
                LoseCombat();
                _flow.CompleteDefeat();
            }

            BattleResult result = _flow.Result;
            Assert.That(result.IsVictory, Is.False);
            Assert.That(result.Reward.HasValue, Is.False);
            Assert.That(result.RoundNumber, Is.EqualTo(2));
            Assert.That(result.ClearedRoundCount, Is.EqualTo(1));
            Assert.That(_host.LostCount, Is.EqualTo(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Result_ExtraLossOrExit_SeparatesReachedAndClearedRounds(bool isLoss)
        {
            StartExtra();
            _host.Reward = new BattleReward(1, 1);

            if (isLoss)
            {
                LoseCombat();
            }
            else
            {
                _flow.TryExitWithVictory();
            }

            // 보상은 임무를 완수한 때의 값을 유지한다.
            AssertVictory(roundNumber: 3, clearedRoundCount: 2, extraOrdinal: 0);
        }

        private void StartExtra()
        {
            _flow.TryStart(NormalRoundCount, true);
            WinRound();
            WinRound();
            Assert.That(_flow.IsExtraActive.Value, Is.True);
        }

        private void WinRound()
        {
            WinCombat();
            _flow.CompleteVictory();
        }

        private void WinCombat()
        {
            _flow.RequestReady();
            _flow.CompleteReady();
            _flow.WinCombat();
        }

        private void LoseCombat()
        {
            _flow.RequestReady();
            _flow.CompleteReady();
            _flow.LoseCombat();
        }

        private void AssertVictory(int roundNumber, int clearedRoundCount, int extraOrdinal)
        {
            BattleResult result = _flow.Result;
            Assert.That(result.IsVictory, Is.True);
            Assert.That(result.RoundNumber, Is.EqualTo(roundNumber), "도달 회차");
            Assert.That(result.ClearedRoundCount, Is.EqualTo(clearedRoundCount), "이긴 회차 수");
            Assert.That(result.ExtraOrdinal, Is.EqualTo(extraOrdinal), "엑스트라 서수");
            Assert.That(result.Reward.Value.Mana, Is.EqualTo(RewardMana));
            Assert.That(result.Reward.Value.Experience, Is.EqualTo(RewardExperience));
            Assert.That(_host.Missions, Is.EqualTo(new[] { result.Reward.Value }), "임무 통지와 결과는 같은 보상을 쓴다.");
        }

        private sealed class FakeHost : IRoundHost
        {
            public readonly List<string> Trace = new List<string>();
            public readonly List<BattleReward> Missions = new List<BattleReward>();

            public BattleReward? Reward;
            public Action<RoundPhase> Exited;
            public Action<RoundPhase> Entered;

            public int WonCount { get; private set; }

            public int LostCount { get; private set; }

            public BattleReward ReadReward()
            {
                return Reward ?? throw new InvalidOperationException("보상 없음");
            }

            public void NotifyPhaseExited(RoundPhase phase)
            {
                Trace.Add($"Exit {phase}");
                Exited?.Invoke(phase);
            }

            public void NotifyPhaseEntered(RoundPhase phase)
            {
                Trace.Add($"Enter {phase}");
                Entered?.Invoke(phase);
            }

            public void PublishMissionCompleted(BattleReward reward)
            {
                Missions.Add(reward);
            }

            public void PublishBattleWon()
            {
                WonCount++;
            }

            public void PublishBattleLost()
            {
                LostCount++;
            }
        }
    }
}
