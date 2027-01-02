using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Common.Scripts.SceneTransfer;
using NUnit.Framework;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Battle.Waves.Infrastructure.Contracts;
using Tatica.Content.Battlefields;
using Tatica.Content.Battlefields.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tatica.Tests.Editor.Battle.Rounds
{
    /// <summary>
    /// RoundCoordinator의 전환 순서와 관측값을 고정한다. Exit는 이전 값을, Enter는 확정된 새 값을 읽어야 한다.
    /// 전투 결과는 이벤트로 주입하므로 실제 전투·화면·입력은 검증하지 않는다.
    /// </summary>
    public class RoundCoordinatorTransitionTests
    {
        private const int NormalRoundCount = 3;
        private const int LastNormalRound = NormalRoundCount;
        private const int FirstExtraRound = NormalRoundCount + 1;
        private const int MaxFailureCount = 3;
        private const int RewardMana = 70;
        private const int RewardExperience = 30;
        private const float PhaseDurationSeconds = 0.01f;
        private const double TransitionTimeoutSeconds = 5;
        private const double SettleSeconds = 0.1;

        private readonly List<string> _trace = new List<string>();
        private readonly Dictionary<Type, Delegate> _originalHandlers = new Dictionary<Type, Delegate>();

        private Dictionary<Type, Delegate> _eventHandlers;
        private FieldInfo _storeInstanceField;
        private object _originalStore;
        private GameObject _storeObject;
        private GameObject _coordinatorObject;
        private BattlefieldAsset _battlefield;
        private UnitAsset _invaderUnit;
        private UnitLoadoutAsset _invader;
        private RoundCoordinator _coordinator;
        private bool _isEnabled;
        private int _missionCompletedCount;
        private int _battleWinCount;
        private int _battleLoseCount;
        private bool _wasExtraActiveAtBattleWin;

        [SetUp]
        public void SetUp()
        {
            _trace.Clear();
            _isEnabled = false;
            _missionCompletedCount = 0;
            _battleWinCount = 0;
            _battleLoseCount = 0;
            _wasExtraActiveAtBattleWin = false;

            // 다른 테스트가 남긴 구독이 통지 횟수에 섞이지 않게 비우고, 종료할 때 그대로 되돌린다.
            _eventHandlers = (Dictionary<Type, Delegate>)GetField(typeof(GlobalEventBus), "Handlers").GetValue(null);
            _originalHandlers.Clear();
            foreach (KeyValuePair<Type, Delegate> handler in _eventHandlers)
            {
                _originalHandlers.Add(handler.Key, handler.Value);
            }
            _eventHandlers.Clear();

            _storeInstanceField = GetField(typeof(SceneSingleton<SceneTransferStore>), "_instance");
            _originalStore = _storeInstanceField.GetValue(null);

            _battlefield = ScriptableObject.CreateInstance<BattlefieldAsset>();
            // 회차는 목록 순서로 정한다. roundIndex는 실제 에셋처럼 순서와 어긋나게 둔다.
            SetField(_battlefield, "rounds", Enumerable.Range(0, NormalRoundCount)
                .Select(index => new RoundRecord { roundIndex = NormalRoundCount - index })
                .ToList());
            SetField(_battlefield, "reward", new RewardRecord { mana = RewardMana, experience = RewardExperience });

            _invaderUnit = ScriptableObject.CreateInstance<UnitAsset>();
            _invader = ScriptableObject.CreateInstance<UnitLoadoutAsset>();
            SetField(_invader, "unit", _invaderUnit);

            _storeObject = new GameObject("SceneTransferStore(Test)");
            SceneTransferStore store = _storeObject.AddComponent<SceneTransferStore>();
            store.selectedBattlefield.Set(_battlefield);
            _storeInstanceField.SetValue(null, store);

            _coordinatorObject = new GameObject("RoundCoordinator(Test)");
            _coordinatorObject.AddComponent<BattleFlowFactory>();
            _coordinator = _coordinatorObject.AddComponent<RoundCoordinator>();
            SetField(_coordinator, "readyPhaseDuration", PhaseDurationSeconds);
            SetField(_coordinator, "endPhaseDuration", PhaseDurationSeconds);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                DisableCoordinator();
            }
            finally
            {
                _eventHandlers.Clear();
                foreach (KeyValuePair<Type, Delegate> handler in _originalHandlers)
                {
                    _eventHandlers.Add(handler.Key, handler.Value);
                }
                _storeInstanceField.SetValue(null, _originalStore);

                UnityEngine.Object.DestroyImmediate(_coordinatorObject);
                UnityEngine.Object.DestroyImmediate(_storeObject);
                UnityEngine.Object.DestroyImmediate(_battlefield);
                UnityEngine.Object.DestroyImmediate(_invader);
                UnityEngine.Object.DestroyImmediate(_invaderUnit);
            }
        }

        [Test]
        public void StartRound_FirstEntry_NotifiesMaintenanceAfterAdvancingRound()
        {
            StartBattle();

            AssertTrace(
                "앞 Enter Maintenance | Maintenance R1 F0",
                "뒤 Enter Maintenance | Maintenance R1 F0");
            Assert.That(_coordinator.RemainingFailCount, Is.EqualTo(MaxFailureCount));
        }

        [Test]
        public void StartRound_AlreadyStarted_ReportsAndKeepsState()
        {
            StartBattle();
            _trace.Clear();

            LogAssert.Expect(LogType.Error, new Regex("이미 시작한 전장"));
            _coordinator.StartRound();

            AssertTrace();
            Assert.That(_coordinator.RoundNumber, Is.EqualTo(1));
            Assert.That(_coordinator.AttemptNumber, Is.EqualTo(1));
        }

        [Test]
        public void StartRound_InvadersWithSameUnitId_ThrowsBeforeMaintenance()
        {
            var duplicate = ScriptableObject.CreateInstance<UnitLoadoutAsset>();
            try
            {
                SetField(duplicate, "unit", _invaderUnit);
                var rounds = (List<RoundRecord>)GetField(typeof(BattlefieldAsset), "rounds").GetValue(_battlefield);
                rounds[0].spawnEntries.Add(new SpawnEntryRecord { invader = _invader });
                rounds[LastNormalRound - 1].spawnEntries.Add(new SpawnEntryRecord { invader = duplicate });

                Assert.That(() => StartBattle(), Throws.InvalidOperationException.With.Message.Contains("같은 유닛 ID"));

                AssertTrace();
                Assert.That(_coordinator.RoundNumber, Is.Zero, "진행을 시작하지 않아야 한다.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(duplicate);
            }
        }

        [Test]
        public void RoundNumber_BeforeStart_IsZeroWithoutDefinition()
        {
            Assert.That(_coordinator.RoundNumber, Is.Zero);
            Assert.That(_coordinator.CurrentExtraOrdinal, Is.EqualTo(-1));
            Assert.That(_coordinator.RemainingFailCount, Is.EqualTo(MaxFailureCount));
            Assert.That(() => _coordinator.GetCurrentRoundDefinition(), Throws.InvalidOperationException);
        }

        [UnityTest]
        public IEnumerator GetCurrentRoundDefinition_EachRound_FollowsListOrderThenExtra()
        {
            return Run(Steps());

            IEnumerator Steps()
            {
                // 라운드마다 등장 수를 다르게 넣어 에셋의 목록 순서가 그대로 전달되는지 확인한다.
                var rounds = (List<RoundRecord>)GetField(typeof(BattlefieldAsset), "rounds").GetValue(_battlefield);
                for (int position = 0; position < NormalRoundCount; position++)
                {
                    rounds[position].spawnEntries.Add(new SpawnEntryRecord { invader = _invader, count = position + 1 });
                }
                EnableExtraRounds();
                GetExtraRounds().baseRound.spawnEntries.Add(new SpawnEntryRecord { invader = _invader });
                StartBattle();

                for (int position = 0; position < NormalRoundCount; position++)
                {
                    RoundDefinition expected = _coordinator.Battlefield.Rounds[position];
                    Assert.That(expected.Spawns.Single().Count, Is.EqualTo(position + 1), $"{position + 1}회차 구성");
                    Assert.That(_coordinator.GetInvaderLoadout(expected.Spawns[0].Invader.Id), Is.SameAs(_invader));
                    Assert.That(_coordinator.GetCurrentRoundDefinition(), Is.SameAs(expected), $"{position + 1}회차");

                    yield return EnterCombat();
                    Assert.That(_coordinator.GetCurrentRoundDefinition(), Is.SameAs(expected),
                        $"{position + 1}회차 전투는 정비에서 본 구성을 쓴다.");

                    PublishWin();
                    yield return WaitFor(RoundPhase.Maintenance);
                }

                Assert.That(_coordinator.RoundNumber, Is.EqualTo(FirstExtraRound));
                Assert.That(_coordinator.GetCurrentRoundDefinition(), Is.SameAs(_coordinator.Battlefield.ExtraRounds.BaseRound));
            }
        }

        [UnityTest]
        public IEnumerator CombatResult_SingleRoundWin_CompletesMissionThenWins()
        {
            return Run(Steps());

            IEnumerator Steps()
            {
                SetField(_battlefield, "rounds", new List<RoundRecord> { new RoundRecord() });
                StartBattle();

                yield return FinishCombat(PublishWin, RoundPhase.BattleWin);
                yield return Settle();

                Assert.That(_coordinator.RoundNumber, Is.EqualTo(1));
                AssertNotificationCounts(missionCompleted: 1, battleWin: 1, battleLose: 0);
            }
        }

        [Test]
        public void SetReady_DuringMaintenanceEnter_RunsAfterAllListenersAreNotified()
        {
            _coordinator.RegisterListener(new PhaseReaction(RoundPhase.Maintenance, () => _coordinator.SetReady()));

            StartBattle();

            AssertTrace(
                "앞 Enter Maintenance | Maintenance R1 F0",
                "뒤 Enter Maintenance | Maintenance R1 F0",
                "앞 Exit Maintenance | Maintenance R1 F0",
                "뒤 Exit Maintenance | Maintenance R1 F0",
                "앞 Enter Ready | Ready R1 F0",
                "뒤 Enter Ready | Ready R1 F0");
        }

        [UnityTest]
        public IEnumerator CombatResult_NormalWin_AdvancesRoundAfterEndExit()
        {
            return Run(Steps());

            IEnumerator Steps()
            {
                StartBattle();
                yield return EnterCombat();
                _trace.Clear();

                PublishWin();
                yield return WaitFor(RoundPhase.Maintenance);

                AssertTrace(
                    "앞 Exit Combat | Combat R1 F0",
                    "뒤 Exit Combat | Combat R1 F0",
                    "앞 Enter End | End R1 F0",
                    "뒤 Enter End | End R1 F0",
                    "앞 Exit End | End R1 F0",
                    "뒤 Exit End | End R1 F0",
                    "앞 Enter Maintenance | Maintenance R2 F0",
                    "뒤 Enter Maintenance | Maintenance R2 F0");
                AssertNotificationCounts(missionCompleted: 0, battleWin: 0, battleLose: 0);
            }
        }

        [UnityTest]
        public IEnumerator CombatResult_FirstLoss_RetriesSameRound()
        {
            return Run(Steps());

            IEnumerator Steps()
            {
                StartBattle();
                yield return EnterCombat();
                _trace.Clear();

                PublishLoss();
                yield return WaitFor(RoundPhase.Maintenance);

                // 패배 수는 Enter보다 먼저 확정되므로 등록 순서와 관계없이 같은 값을 읽는다.
                AssertTrace(
                    "앞 Exit Combat | Combat R1 F0",
                    "뒤 Exit Combat | Combat R1 F0",
                    "앞 Enter RoundLose | RoundLose R1 F1",
                    "뒤 Enter RoundLose | RoundLose R1 F1",
                    "앞 Exit RoundLose | RoundLose R1 F1",
                    "뒤 Exit RoundLose | RoundLose R1 F1",
                    "앞 Enter Maintenance | Maintenance R1 F1",
                    "뒤 Enter Maintenance | Maintenance R1 F1");
                AssertNotificationCounts(missionCompleted: 0, battleWin: 0, battleLose: 0);
            }
        }

        [UnityTest]
        public IEnumerator CombatResult_WinAfterRetries_AdvancesRoundOnce([Values(1, 2)] int lossCount)
        {
            return Run(Steps());

            IEnumerator Steps()
            {
                StartBattle();
                for (int loss = 1; loss <= lossCount; loss++)
                {
                    yield return FinishCombat(PublishLoss, RoundPhase.Maintenance);

                    Assert.That(_coordinator.RoundNumber, Is.EqualTo(1), "재도전은 같은 회차여야 한다.");
                    Assert.That(_coordinator.AttemptNumber, Is.EqualTo(loss + 1), "재도전마다 시도가 한 번 올라야 한다.");
                    Assert.That(_coordinator.RoundFailCount.Value, Is.EqualTo(loss));
                    Assert.That(_coordinator.RemainingFailCount, Is.EqualTo(MaxFailureCount - loss));
                }

                yield return FinishCombat(PublishWin, RoundPhase.Maintenance);

                Assert.That(_coordinator.RoundNumber, Is.EqualTo(2), "재도전 뒤 승리는 회차를 한 번만 올려야 한다.");
                Assert.That(_coordinator.AttemptNumber, Is.EqualTo(1), "새 회차는 첫 시도부터 센다.");
                Assert.That(_coordinator.RoundFailCount.Value, Is.EqualTo(lossCount));
            }
        }

        [UnityTest]
        public IEnumerator CombatResult_ThirdLoss_EndsBattleWithoutRetry()
        {
            return Run(Steps());

            IEnumerator Steps()
            {
                StartBattle();
                yield return FinishCombat(PublishLoss, RoundPhase.Maintenance);
                yield return FinishCombat(PublishLoss, RoundPhase.Maintenance);
                yield return EnterCombat();
                _trace.Clear();

                PublishLoss();
                yield return WaitFor(RoundPhase.BattleLose);
                yield return Settle();

                AssertTrace(
                    "앞 Exit Combat | Combat R1 F2",
                    "뒤 Exit Combat | Combat R1 F2",
                    "앞 Enter RoundLose | RoundLose R1 F3",
                    "뒤 Enter RoundLose | RoundLose R1 F3",
                    "앞 Exit RoundLose | RoundLose R1 F3",
                    "뒤 Exit RoundLose | RoundLose R1 F3",
                    "앞 Enter BattleLose | BattleLose R1 F3",
                    "뒤 Enter BattleLose | BattleLose R1 F3",
                    "통지 BattleLose");
                Assert.That(_coordinator.RemainingFailCount, Is.Zero);
                AssertNotificationCounts(missionCompleted: 0, battleWin: 0, battleLose: 1);
            }
        }

        [UnityTest]
        public IEnumerator CombatResult_LastNormalWinWithoutExtra_CompletesMissionThenWins()
        {
            return Run(Steps());

            IEnumerator Steps()
            {
                StartBattle();
                yield return WinUntilRound(LastNormalRound);
                yield return EnterCombat();
                _trace.Clear();

                PublishWin();
                yield return WaitFor(RoundPhase.BattleWin);
                yield return Settle();

                AssertTrace(
                    "앞 Exit Combat | Combat R3 F0",
                    "뒤 Exit Combat | Combat R3 F0",
                    "앞 Enter End | End R3 F0",
                    "뒤 Enter End | End R3 F0",
                    "통지 MissionCompleted 마나70 경험치30",
                    "앞 Exit End | End R3 F0",
                    "뒤 Exit End | End R3 F0",
                    "앞 Enter BattleWin | BattleWin R3 F0",
                    "뒤 Enter BattleWin | BattleWin R3 F0",
                    "통지 BattleWin");
                AssertNotificationCounts(missionCompleted: 1, battleWin: 1, battleLose: 0);
            }
        }

        [UnityTest]
        public IEnumerator CombatResult_LastNormalWinWithExtra_CompletesMissionAndContinues()
        {
            return Run(Steps());

            IEnumerator Steps()
            {
                EnableExtraRounds();
                StartBattle();
                yield return WinUntilRound(LastNormalRound);
                yield return EnterCombat();
                _trace.Clear();

                PublishWin();
                yield return WaitFor(RoundPhase.Maintenance);

                AssertTrace(
                    "앞 Exit Combat | Combat R3 F0",
                    "뒤 Exit Combat | Combat R3 F0",
                    "앞 Enter End | End R3 F0",
                    "뒤 Enter End | End R3 F0",
                    "통지 MissionCompleted 마나70 경험치30",
                    "앞 Exit End | End R3 F0",
                    "뒤 Exit End | End R3 F0",
                    "앞 Enter Maintenance | Maintenance R4 F0",
                    "뒤 Enter Maintenance | Maintenance R4 F0");
                Assert.That(_coordinator.CurrentExtraOrdinal, Is.Zero);
                Assert.That(_coordinator.IsExtraRoundActive.Value, Is.True);
                Assert.That(_coordinator.RemainingFailCount, Is.Zero);

                yield return FinishCombat(PublishWin, RoundPhase.Maintenance);

                Assert.That(_coordinator.CurrentExtraOrdinal, Is.EqualTo(1));
                AssertNotificationCounts(missionCompleted: 1, battleWin: 0, battleLose: 0);
            }
        }

        [UnityTest]
        public IEnumerator CombatResult_ExtraLoss_WinsBattleWithoutAddingFailure()
        {
            return Run(Steps());

            IEnumerator Steps()
            {
                EnableExtraRounds();
                StartBattle();
                yield return FinishCombat(PublishLoss, RoundPhase.Maintenance);
                yield return WinUntilRound(FirstExtraRound);
                yield return EnterCombat();
                _trace.Clear();

                PublishLoss();
                yield return Settle();

                AssertTrace(
                    "앞 Exit Combat | Combat R4 F1",
                    "뒤 Exit Combat | Combat R4 F1",
                    "앞 Enter BattleWin | BattleWin R4 F1",
                    "뒤 Enter BattleWin | BattleWin R4 F1",
                    "통지 BattleWin");
                Assert.That(_wasExtraActiveAtBattleWin, Is.False, "승리 통지 전에 엑스트라 표시를 내려야 한다.");
                Assert.That(_coordinator.IsExtraRoundActive.Value, Is.False);
                AssertNotificationCounts(missionCompleted: 1, battleWin: 1, battleLose: 0);
            }
        }

        [UnityTest]
        public IEnumerator ConfirmExtraClearAndExit_RepeatedRequest_WinsBattleOnce(
            [Values(RoundPhase.Maintenance, RoundPhase.Ready, RoundPhase.Combat)] RoundPhase exitPhase)
        {
            return Run(Steps());

            IEnumerator Steps()
            {
                EnableExtraRounds();
                StartBattle();
                yield return WinUntilRound(FirstExtraRound);
                if (exitPhase != RoundPhase.Maintenance)
                {
                    _coordinator.SetReady();
                }
                if (exitPhase == RoundPhase.Combat)
                {
                    yield return WaitFor(RoundPhase.Combat);
                }
                Assert.That(_coordinator.CurrentState, Is.EqualTo(exitPhase));
                _trace.Clear();

                _coordinator.ConfirmExtraClearAndExit();
                LogAssert.Expect(LogType.Error, new Regex("부적합 상태에서 호출"));
                _coordinator.ConfirmExtraClearAndExit();
                yield return Settle();

                // Ready에서 퇴장해도 남아 있던 대기가 전투를 시작하지 않아야 한다.
                AssertTrace(
                    $"앞 Exit {exitPhase} | {exitPhase} R4 F0",
                    $"뒤 Exit {exitPhase} | {exitPhase} R4 F0",
                    "앞 Enter BattleWin | BattleWin R4 F0",
                    "뒤 Enter BattleWin | BattleWin R4 F0",
                    "통지 BattleWin");
                Assert.That(_wasExtraActiveAtBattleWin, Is.False);
                Assert.That(_coordinator.IsExtraRoundActive.Value, Is.False);
                AssertNotificationCounts(missionCompleted: 1, battleWin: 1, battleLose: 0);
            }
        }

        [Test]
        public void CombatResult_OutsideCombat_IsIgnored()
        {
            StartBattle();
            _trace.Clear();

            PublishWin();
            PublishLoss();

            AssertTrace();
            Assert.That(_coordinator.CurrentState, Is.EqualTo(RoundPhase.Maintenance));
        }

        [UnityTest]
        public IEnumerator OnDisable_PendingReady_CancelsTransitionAndSubscriptions()
        {
            return Run(Steps());

            IEnumerator Steps()
            {
                StartBattle();
                _coordinator.SetReady();
                _trace.Clear();

                DisableCoordinator();
                yield return Settle();

                AssertTrace();
                Assert.That(_coordinator.CurrentState, Is.EqualTo(RoundPhase.Ready));
                Assert.That(_eventHandlers.ContainsKey(typeof(WaveCleared)), Is.False);
                Assert.That(_eventHandlers.ContainsKey(typeof(SummonerDowned)), Is.False);
            }
        }

        [UnityTest]
        public IEnumerator OnEnable_AfterCanceledDelays_TransitionsAgain()
        {
            return Run(Steps());

            IEnumerator Steps()
            {
                StartBattle();

                _coordinator.SetReady();
                yield return ToggleTwice(RoundPhase.Ready);
                yield return WaitFor(RoundPhase.Combat);

                PublishWin();
                yield return ToggleTwice(RoundPhase.End);
                yield return WaitFor(RoundPhase.Maintenance);
                Assert.That(_coordinator.RoundNumber, Is.EqualTo(2));

                yield return EnterCombat();
                PublishLoss();
                yield return ToggleTwice(RoundPhase.RoundLose);
                yield return WaitFor(RoundPhase.Maintenance);
                _trace.Clear();
                yield return Settle();

                AssertTrace();
                Assert.That(_coordinator.RoundNumber, Is.EqualTo(2));
                Assert.That(_coordinator.AttemptNumber, Is.EqualTo(2));
                Assert.That(_coordinator.RoundFailCount.Value, Is.EqualTo(1), "다시 켜도 패배 기록을 지우지 않는다.");
            }

            IEnumerator ToggleTwice(RoundPhase phase)
            {
                _trace.Clear();
                for (int count = 0; count < 2; count++)
                {
                    DisableCoordinator();
                    yield return Settle();
                    Assert.That(_coordinator.CurrentState, Is.EqualTo(phase), "취소한 대기가 다음 페이즈로 넘기면 안 된다.");

                    EnableCoordinator();
                    AssertTrace();
                }
            }
        }

        [UnityTest]
        public IEnumerator FailureCountChange_Loss_IsNotifiedBeforeEnter()
        {
            return Run(Steps());

            IEnumerator Steps()
            {
                TraceValueChanges();
                StartBattle();
                yield return EnterCombat();
                _trace.Clear();

                PublishLoss();
                yield return WaitFor(RoundPhase.Maintenance);

                AssertTrace(
                    "앞 Exit Combat | Combat R1 F0",
                    "뒤 Exit Combat | Combat R1 F0",
                    "변경 FailureCount 1",
                    "앞 Enter RoundLose | RoundLose R1 F1",
                    "뒤 Enter RoundLose | RoundLose R1 F1",
                    "앞 Exit RoundLose | RoundLose R1 F1",
                    "뒤 Exit RoundLose | RoundLose R1 F1",
                    "앞 Enter Maintenance | Maintenance R1 F1",
                    "뒤 Enter Maintenance | Maintenance R1 F1");
            }
        }

        [UnityTest]
        public IEnumerator ExtraActiveChange_EnterAndLoseExtra_IsNotifiedOncePerChange()
        {
            return Run(Steps());

            IEnumerator Steps()
            {
                TraceValueChanges();
                EnableExtraRounds();
                StartBattle();
                yield return WinUntilRound(LastNormalRound);
                yield return EnterCombat();
                _trace.Clear();

                PublishWin();
                yield return WaitFor(RoundPhase.Maintenance);

                AssertTrace(
                    "앞 Exit Combat | Combat R3 F0",
                    "뒤 Exit Combat | Combat R3 F0",
                    "앞 Enter End | End R3 F0",
                    "뒤 Enter End | End R3 F0",
                    "통지 MissionCompleted 마나70 경험치30",
                    "앞 Exit End | End R3 F0",
                    "뒤 Exit End | End R3 F0",
                    "변경 IsExtraActive True",
                    "앞 Enter Maintenance | Maintenance R4 F0",
                    "뒤 Enter Maintenance | Maintenance R4 F0");

                _trace.Clear();
                yield return FinishCombat(PublishWin, RoundPhase.Maintenance);
                AssertNoValueChange("엑스트라 안에서 다음 회차로 가도 값은 그대로다.");

                yield return EnterCombat();
                _trace.Clear();
                PublishLoss();
                yield return Settle();

                AssertTrace(
                    "앞 Exit Combat | Combat R5 F0",
                    "뒤 Exit Combat | Combat R5 F0",
                    "변경 IsExtraActive False",
                    "앞 Enter BattleWin | BattleWin R5 F0",
                    "뒤 Enter BattleWin | BattleWin R5 F0",
                    "통지 BattleWin");
            }
        }

        [UnityTest]
        public IEnumerator ValueChanges_NormalWinAndRetryMaintenance_AreNotRepeated()
        {
            return Run(Steps());

            IEnumerator Steps()
            {
                TraceValueChanges();
                StartBattle();
                AssertNoValueChange("첫 정비에서는 기록이 바뀌지 않는다.");

                yield return FinishCombat(PublishWin, RoundPhase.Maintenance);
                AssertNoValueChange("일반 승리는 패배 수와 엑스트라 여부를 바꾸지 않는다.");

                yield return FinishCombat(PublishLoss, RoundPhase.Maintenance);
                Assert.That(ValueChanges(), Is.EqualTo(new[] { "변경 FailureCount 1" }),
                    "재도전 정비에서 패배 수를 다시 알리지 않아야 한다.");
            }
        }

        /// <summary>값 변경도 단계·전역 통지와 같은 기록에 남겨 서로의 순서를 비교한다.</summary>
        private void TraceValueChanges()
        {
            _coordinator.RoundFailCount.OnChange += value => _trace.Add($"변경 FailureCount {value}");
            _coordinator.IsExtraRoundActive.OnChange += value => _trace.Add($"변경 IsExtraActive {value}");
        }

        private string[] ValueChanges()
        {
            return _trace.Where(entry => entry.StartsWith("변경 ", StringComparison.Ordinal)).ToArray();
        }

        private void AssertNoValueChange(string reason)
        {
            Assert.That(ValueChanges(), Is.Empty, reason);
        }

        /// <summary>편집 모드에서는 Unity 메시지가 오지 않으므로 OnEnable → StartRound 순서를 직접 재현한다.</summary>
        private void StartBattle()
        {
            _coordinator.RegisterListener(new PhaseObserver("앞", _coordinator, _trace));
            _coordinator.RegisterListener(new PhaseObserver("뒤", _coordinator, _trace));
            EnableCoordinator();

            GlobalEventBus.Subscribe<MissionCompleted>(HandleMissionCompleted);
            GlobalEventBus.Subscribe<BattleWon>(HandleBattleWin);
            GlobalEventBus.Subscribe<BattleLost>(HandleBattleLose);

            _coordinator.StartRound();
        }

        private void EnableCoordinator()
        {
            Invoke("OnEnable");
            _isEnabled = true;
        }

        private void DisableCoordinator()
        {
            if (_isEnabled)
            {
                _isEnabled = false;
                Invoke("OnDisable");
            }
        }

        private void EnableExtraRounds()
        {
            GetExtraRounds().enabled = true;
        }

        private ExtraRoundRecord GetExtraRounds()
        {
            return (ExtraRoundRecord)GetField(typeof(BattlefieldAsset), "extraRounds").GetValue(_battlefield);
        }

        private IEnumerator EnterCombat()
        {
            _coordinator.SetReady();
            yield return WaitFor(RoundPhase.Combat);
        }

        private IEnumerator FinishCombat(Action publishResult, RoundPhase nextPhase)
        {
            yield return EnterCombat();
            publishResult();
            yield return WaitFor(nextPhase);
        }

        private IEnumerator WinUntilRound(int roundNumber)
        {
            while (_coordinator.RoundNumber < roundNumber)
            {
                int previousRound = _coordinator.RoundNumber;
                yield return FinishCombat(PublishWin, RoundPhase.Maintenance);

                // 회차가 오르지 않으면 반복이 끝나지 않으므로 바로 실패시킨다.
                Assert.That(_coordinator.RoundNumber, Is.EqualTo(previousRound + 1), "승리마다 회차가 한 번 올라야 한다.");
            }
        }

        private IEnumerator WaitFor(RoundPhase phase)
        {
            double deadline = EditorApplication.timeSinceStartup + TransitionTimeoutSeconds;
            while (_coordinator.CurrentState != phase)
            {
                if (EditorApplication.timeSinceStartup > deadline)
                {
                    Assert.Fail($"{phase} 전환 시간 초과. 현재 {_coordinator.CurrentState}\n{string.Join("\n", _trace)}");
                }
                yield return null;
            }
        }

        /// <summary>남은 대기 작업이 추가 전환을 만들 시간을 준다.</summary>
        private static IEnumerator Settle()
        {
            double end = EditorApplication.timeSinceStartup + SettleSeconds;
            while (EditorApplication.timeSinceStartup < end)
            {
                yield return null;
            }
        }

        /// <summary>중첩 절차를 펼쳐 편집 모드 테스트가 지원하는 프레임 양보만 전달한다.</summary>
        private static IEnumerator Run(IEnumerator steps)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(steps);
            while (stack.Count > 0)
            {
                if (!stack.Peek().MoveNext())
                {
                    stack.Pop();
                }
                else if (stack.Peek().Current is IEnumerator nested)
                {
                    stack.Push(nested);
                }
                else
                {
                    yield return null;
                }
            }
        }

        private static void PublishWin()
        {
            GlobalEventBus.Publish(new WaveCleared());
        }

        private static void PublishLoss()
        {
            GlobalEventBus.Publish(new SummonerDowned());
        }

        private void HandleMissionCompleted(MissionCompleted completed)
        {
            _missionCompletedCount++;
            _trace.Add($"통지 MissionCompleted 마나{completed.ConfirmedMana} 경험치{completed.ConfirmedExperience}");
        }

        private void HandleBattleWin(BattleWon _)
        {
            _battleWinCount++;
            _wasExtraActiveAtBattleWin = _coordinator.IsExtraRoundActive.Value;
            _trace.Add("통지 BattleWin");
        }

        private void HandleBattleLose(BattleLost _)
        {
            _battleLoseCount++;
            _trace.Add("통지 BattleLose");
        }

        private void AssertTrace(params string[] expected)
        {
            Assert.That(_trace, Is.EqualTo(expected), "실제 순서:\n" + string.Join("\n", _trace));
        }

        private void AssertNotificationCounts(int missionCompleted, int battleWin, int battleLose)
        {
            Assert.That(_missionCompletedCount, Is.EqualTo(missionCompleted), "임무 완수 통지 수");
            Assert.That(_battleWinCount, Is.EqualTo(battleWin), "전장 승리 통지 수");
            Assert.That(_battleLoseCount, Is.EqualTo(battleLose), "전장 패배 통지 수");
        }

        private void Invoke(string methodName)
        {
            MethodInfo method = typeof(RoundCoordinator).GetMethod(
                methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, $"RoundCoordinator.{methodName}을 찾지 못했다.");
            method.Invoke(_coordinator, null);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            GetField(target.GetType(), fieldName).SetValue(target, value);
        }

        private static FieldInfo GetField(Type type, string fieldName)
        {
            FieldInfo field = type.GetField(
                fieldName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"{type.Name}.{fieldName} 필드를 찾지 못했다.");
            return field;
        }

        /// <summary>지정한 페이즈에 들어갈 때 통지 안에서 다른 요청을 보낸다.</summary>
        private sealed class PhaseReaction : IStateListener<RoundPhase>
        {
            private readonly RoundPhase _phase;
            private readonly Action _react;

            public PhaseReaction(RoundPhase phase, Action react)
            {
                _phase = phase;
                _react = react;
            }

            public void OnStateEnter(RoundPhase stateType)
            {
                if (stateType == _phase)
                {
                    _react();
                }
            }

            public void OnStateRun(RoundPhase stateType)
            {
            }

            public void OnStateExit(RoundPhase stateType)
            {
            }
        }

        /// <summary>먼저 또는 나중에 등록해 콜백 시점의 공개 상태를 기록한다.</summary>
        private sealed class PhaseObserver : IStateListener<RoundPhase>
        {
            private readonly string _position;
            private readonly RoundCoordinator _coordinator;
            private readonly List<string> _trace;

            public PhaseObserver(string position, RoundCoordinator coordinator, List<string> trace)
            {
                _position = position;
                _coordinator = coordinator;
                _trace = trace;
            }

            public void OnStateEnter(RoundPhase stateType)
            {
                Record("Enter", stateType);
            }

            public void OnStateRun(RoundPhase stateType)
            {
            }

            public void OnStateExit(RoundPhase stateType)
            {
                Record("Exit", stateType);
            }

            private void Record(string callback, RoundPhase phase)
            {
                _trace.Add($"{_position} {callback} {phase} | {_coordinator.CurrentState} " +
                           $"R{_coordinator.RoundNumber} F{_coordinator.RoundFailCount.Value}");
            }
        }
    }
}
