using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Units.Application;
using Tatica.Battle.Units.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Tests.Editor.Battle.Units
{
    public class UnitActionFlowTests
    {
        private FakeHost _host;
        private UnitActionFlow _flow;

        [SetUp]
        public void SetUp()
        {
            _host = new FakeHost();
            _flow = new UnitActionFlow(_host, canMove: true);
            _host.ReadState = () => _flow.CurrentState;
        }

        [Test]
        public void Start_AfterPreviousSpawn_EntersInitialStateWithoutExit()
        {
            _flow.Start();
            _flow.HandlePhaseEntered(RoundPhase.Maintenance);
            _host.Log.Clear();

            _flow.Start();

            Assert.That(_host.Log, Is.EqualTo(new[] { "Enter Move/Move" }));
        }

        [Test]
        public void Tick_StateChanges_RunsThenExitsOldThenEntersNew()
        {
            _flow.Start();
            _host.Log.Clear();
            _host.HasTarget = true;

            _flow.Tick();

            // 뒤의 값은 통지를 받는 시점에 조회한 상태다.
            Assert.That(_host.Log, Is.EqualTo(new[] { "Run Move/Move", "Exit Move/Move", "Enter Attack/Attack" }));
        }

        [Test]
        public void Tick_StateKept_OnlyRuns()
        {
            _flow.Start();
            _host.Log.Clear();

            _flow.Tick();

            Assert.That(_host.Log, Is.EqualTo(new[] { "Run Move/Move" }));
        }

        [Test]
        public void Tick_TargetLostDuringRun_JudgesWithLatestTarget()
        {
            _flow.Start();
            _host.HasTarget = true;
            _flow.Tick();
            _host.Log.Clear();
            _host.Running = _ => _host.HasTarget = false;

            _flow.Tick();

            Assert.That(_host.Log, Is.EqualTo(new[] { "Run Attack/Attack", "Exit Attack/Attack", "Enter Move/Move" }));
        }

        [Test]
        public void Tick_PhaseChangesDuringRun_JudgesFromChangedState()
        {
            _flow.Start();
            _host.Health = 0f;
            _host.Running = _ => _flow.HandlePhaseEntered(RoundPhase.Maintenance);

            _flow.Tick();

            Assert.That(_flow.CurrentState, Is.EqualTo(UnitActionState.Waiting), "대기 중에는 체력이 0이어도 쓰러지지 않는다.");
        }

        [Test]
        public void Tick_DownedNotificationEndsRound_FinishesInFreezeImmediately()
        {
            // 소환술사가 쓰러졌다는 통지 안에서 라운드가 패배로 넘어간다.
            _flow.Start();
            _host.Log.Clear();
            _host.Health = 0f;
            _host.Entered = state =>
            {
                if (state == UnitActionState.Downed)
                {
                    _flow.HandlePhaseEntered(RoundPhase.RoundLose);
                }
            };

            _flow.Tick();

            Assert.That(_host.Log, Is.EqualTo(new[]
            {
                "Run Move/Move", "Exit Move/Move", "Enter Downed/Downed", "Exit Downed/Downed", "Enter Freeze/Freeze",
            }));
            Assert.That(_flow.CurrentState, Is.EqualTo(UnitActionState.Freeze));
        }

        [Test]
        public void HandlePhaseEntered_SameState_NotifiesAgain()
        {
            _flow.Start();
            _host.Log.Clear();

            _flow.HandlePhaseEntered(RoundPhase.Combat);

            Assert.That(_host.Log, Is.EqualTo(new[] { "Exit Move/Move", "Enter Move/Move" }));
        }

        [Test]
        public void HandlePhaseEntered_Ready_DoesNotNotify()
        {
            _flow.Start();
            _host.Log.Clear();

            _flow.HandlePhaseEntered(RoundPhase.Ready);

            Assert.That(_host.Log, Is.Empty);
        }

        [Test]
        public void FreezeForPreview_WithTarget_StaysFrozen()
        {
            _flow.Start();
            _flow.FreezeForPreview();
            _host.HasTarget = true;

            _flow.Tick();

            Assert.That(_flow.CurrentState, Is.EqualTo(UnitActionState.Freeze));
        }

        private sealed class FakeHost : IUnitActionHost
        {
            public readonly List<string> Log = new List<string>();

            public Func<UnitActionState> ReadState;
            public Action<UnitActionState> Running;
            public Action<UnitActionState> Entered;

            public float Health { get; set; } = 100f;

            public bool HasTarget { get; set; }

            public void NotifyStateExited(UnitActionState state)
            {
                Log.Add($"Exit {state}/{ReadState()}");
            }

            public void NotifyStateEntered(UnitActionState state)
            {
                Log.Add($"Enter {state}/{ReadState()}");
                Entered?.Invoke(state);
            }

            public void NotifyStateRunning(UnitActionState state)
            {
                Log.Add($"Run {state}/{ReadState()}");
                Running?.Invoke(state);
            }
        }
    }
}
