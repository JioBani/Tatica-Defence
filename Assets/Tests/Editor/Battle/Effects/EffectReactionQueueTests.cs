using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tatica.Battle.Effects.Application;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Effects.Domain.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Tests.Editor.Battle.Effects
{
    /// <summary>사건 하나의 반응이 등록 순서와 상관없이 정해진 순서로 한 번씩 처리되고, 지난 대상과 전투에는 실행되지 않는지 검사한다.</summary>
    public class EffectReactionQueueTests
    {
        private List<string> _calls;
        private List<IEffectReaction<string>> _reactions;
        private BattleAttempt _battle;
        private EffectReactionQueue _queue;

        [SetUp]
        public void SetUp()
        {
            _calls = new List<string>();
            _reactions = new List<IEffectReaction<string>>();
            _battle = new BattleAttempt(1, 1);
            _queue = new EffectReactionQueue(() => _battle);
        }

        [TestCase(0, 1, 2, 3)]
        [TestCase(3, 2, 1, 0)]
        [TestCase(2, 0, 3, 1)]
        public void Publish_AnyRegistrationOrder_JudgesByPriorityThenKey(params int[] order)
        {
            var effects = new[]
            {
                new FakeReaction("C", 1, priority: -1, React("C")),
                new FakeReaction("A", 1, priority: 0, React("A1")),
                new FakeReaction("A", 2, priority: 0, React("A2")),
                new FakeReaction("B", 1, priority: 0, React("B")),
            };
            foreach (int position in order)
            {
                _reactions.Add(effects[position]);
            }

            _queue.Publish(_reactions, "적중");

            Assert.That(_calls, Is.EqualTo(new[]
            {
                "판정 C", "판정 A1", "판정 A2", "판정 B", "실행 C", "실행 A1", "실행 A2", "실행 B",
            }));
        }

        [Test]
        public void Publish_EventFromAction_RunsDerivedActionAfterSiblings()
        {
            _reactions.Add(new FakeReaction("A", 1, 0, (battleEvent, requests) =>
            {
                requests.Add(new FakeAction(() =>
                {
                    _calls.Add("실행 A");
                    _queue.Publish(_reactions, "파생");
                }));
            }));
            _reactions.Add(new FakeReaction("B", 1, 0, (battleEvent, requests) =>
            {
                _calls.Add($"판정 B {battleEvent}");
                requests.Add(new FakeAction(() => _calls.Add($"실행 B {battleEvent}")));
            }));

            _queue.Publish(_reactions, "적중");

            Assert.That(_calls, Is.EqualTo(new[]
            {
                "판정 B 적중", "실행 A", "판정 B 파생", "실행 B 적중", "실행 B 파생",
            }));
        }

        [Test]
        public void Publish_EffectsTriggeringEachOther_ReactOncePerCausePath()
        {
            _reactions.Add(CreateChaining("A"));
            _reactions.Add(CreateChaining("B"));

            _queue.Publish(_reactions, "적중");

            // 처음 사건에서 A와 B가 각각 반응하고, 상대의 행동에 한 번씩만 더 반응한다.
            Assert.That(_calls, Is.EqualTo(new[] { "실행 A", "실행 B", "실행 B", "실행 A" }));
        }

        [Test]
        public void Publish_ManyRootEvents_SameEffectReactsToEach()
        {
            _reactions.Add(CreateChaining("A"));

            _queue.Publish(_reactions, "적중");
            _queue.Publish(_reactions, "적중");

            Assert.That(_calls, Is.EqualTo(new[] { "실행 A", "실행 A" }));
        }

        [Test]
        public void Publish_EffectAddedWhileJudging_JoinsFromNextEvent()
        {
            var added = new FakeReaction("B", 1, 0, React("B"));
            _reactions.Add(new FakeReaction("A", 1, 0, (battleEvent, requests) =>
            {
                if (!_reactions.Contains(added))
                {
                    _reactions.Add(added);
                }
            }));

            _queue.Publish(_reactions, "적중");
            Assert.That(_calls, Is.Empty);

            _queue.Publish(_reactions, "적중");
            Assert.That(_calls, Is.EqualTo(new[] { "판정 B", "실행 B" }));
        }

        /// <summary>판정은 사건이 일어난 때의 구성으로 하고, 효과에 딸린 행동은 효과가 남아 있을 때만 실행한다.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void Publish_EffectRemovedBeforeExecution_RunsOnlyIndependentAction(bool isIndependent)
        {
            FakeReaction removed = null;
            _reactions.Add(new FakeReaction("A", 1, 0, (battleEvent, requests) => _reactions.Remove(removed)));
            removed = new FakeReaction("B", 1, 0, (battleEvent, requests) =>
            {
                _calls.Add("판정 B");
                requests.Add(new FakeAction(() => _calls.Add("실행 B")) { IsIndependent = isIndependent });
            });
            _reactions.Add(removed);

            _queue.Publish(_reactions, "적중");

            Assert.That(_calls, Is.EqualTo(isIndependent ? new[] { "판정 B", "실행 B" } : new[] { "판정 B" }));
        }

        [Test]
        public void Publish_TargetGoneBeforeExecution_SkipsAction()
        {
            bool isValid = true;
            _reactions.Add(new FakeReaction("A", 1, 0,
                (battleEvent, requests) => requests.Add(new FakeAction(() => isValid = false))));
            _reactions.Add(new FakeReaction("B", 1, 0,
                (battleEvent, requests) => requests.Add(new FakeAction(() => _calls.Add("실행 B"), () => isValid))));

            _queue.Publish(_reactions, "적중");

            Assert.That(_calls, Is.Empty);
        }

        [TestCase(0)]
        [TestCase(2)]
        public void Publish_BattleEndedOrRetriedBeforeExecution_SkipsIndependentActionToo(int newAttempt)
        {
            _reactions.Add(new FakeReaction("A", 1, 0, (battleEvent, requests) => requests.Add(new FakeAction(
                () => _battle = newAttempt == 0 ? BattleAttempt.None : new BattleAttempt(1, newAttempt)))));
            _reactions.Add(new FakeReaction("B", 1, 0, (battleEvent, requests) => requests.Add(
                new FakeAction(() => _calls.Add("실행 B")) { IsIndependent = true })));

            _queue.Publish(_reactions, "적중");

            Assert.That(_calls, Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Publish_EffectThrows_DropsRemainingRequestsAndStaysUsable(bool throwsInAction)
        {
            var error = new InvalidOperationException("효과 실패");
            bool isBroken = true;
            _reactions.Add(new FakeReaction("A", 1, 0, React("A")));
            _reactions.Add(new FakeReaction("B", 1, -1, (battleEvent, requests) =>
            {
                requests.Add(new FakeAction(() => ThrowIf(isBroken && throwsInAction)));
            }));
            _reactions.Add(new FakeReaction("C", 1, 0, (battleEvent, requests) => ThrowIf(isBroken && !throwsInAction)));

            Assert.That(() => _queue.Publish(_reactions, "적중"), Throws.Exception.SameAs(error));
            Assert.That(_calls, Is.EqualTo(new[] { "판정 A" }));

            isBroken = false;
            _calls.Clear();
            _queue.Publish(_reactions, "적중");
            Assert.That(_calls, Is.EqualTo(new[] { "판정 A", "실행 A" }), "앞에서 실패한 사건의 요청이 섞이면 안 된다.");

            void ThrowIf(bool condition)
            {
                if (condition)
                {
                    throw error;
                }
            }
        }

        [Test]
        public void Publish_DuplicateKey_Throws()
        {
            _reactions.Add(new FakeReaction("A", 1, 0, React("첫째")));
            _reactions.Add(new FakeReaction("A", 1, 1, React("둘째")));

            Assert.That(() => _queue.Publish(_reactions, "적중"),
                Throws.InvalidOperationException.With.Message.Contains("A"));
            Assert.That(_calls, Is.Empty);
        }

        private Action<string, IEffectRequests> React(string name)
        {
            return (battleEvent, requests) =>
            {
                _calls.Add($"판정 {name}");
                requests.Add(new FakeAction(() => _calls.Add($"실행 {name}")));
            };
        }

        /// <summary>반응할 때마다 같은 사건을 다시 일으키는 효과.</summary>
        private FakeReaction CreateChaining(string name)
        {
            return new FakeReaction(name, 1, 0, (battleEvent, requests) => requests.Add(new FakeAction(() =>
            {
                _calls.Add($"실행 {name}");
                _queue.Publish(_reactions, battleEvent);
            })));
        }

        private sealed class FakeReaction : IEffectReaction<string>
        {
            private readonly Action<string, IEffectRequests> _react;

            public FakeReaction(string definitionId, long owner, int priority, Action<string, IEffectRequests> react)
            {
                Key = new EffectKey(definitionId, new UnitSpawnId(owner));
                Priority = priority;
                _react = react;
            }

            public EffectKey Key { get; }

            public int Priority { get; }

            public void React(string battleEvent, IEffectRequests requests)
            {
                _react(battleEvent, requests);
            }
        }

        private sealed class FakeAction : IEffectAction
        {
            private readonly Action _execute;
            private readonly Func<bool> _readValid;

            public FakeAction(Action execute, Func<bool> readValid = null)
            {
                _execute = execute;
                _readValid = readValid ?? (() => true);
            }

            public bool IsIndependent { get; set; }

            public bool HasValidTarget => _readValid();

            public void Execute()
            {
                _execute();
            }
        }
    }
}
