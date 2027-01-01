using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Tatica.Battle.Hud.Presentation.Contracts;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tatica.Tests.Editor.Battle.Hud
{
    /// <summary>편집 모드에서는 Unity 메시지가 오지 않으므로 OnEnable과 OnDisable을 직접 호출한다.</summary>
    public class BattleUiQueueTests
    {
        private readonly List<string> _started = new List<string>();

        private GameObject _object;
        private BattleUiQueue _queue;

        [SetUp]
        public void SetUp()
        {
            _started.Clear();
            _object = new GameObject("BattleUiQueue(Test)");
            _queue = _object.AddComponent<BattleUiQueue>();
            Invoke("OnEnable");
        }

        [TearDown]
        public void TearDown()
        {
            Invoke("OnDisable");
            UnityEngine.Object.DestroyImmediate(_object);
        }

        [Test]
        public void Enqueue_WhileRunning_StartsInOrderAfterPreviousEnds()
        {
            var first = new UniTaskCompletionSource();
            _queue.Enqueue(Display("첫째", first.Task));
            _queue.Enqueue(Display("둘째", UniTask.CompletedTask));
            Assert.That(_started, Is.EqualTo(new[] { "첫째" }), "비어 있으면 바로 시작하고 다음 표시는 기다린다.");

            first.TrySetResult();

            Assert.That(_started, Is.EqualTo(new[] { "첫째", "둘째" }));
        }

        [Test]
        public void Enqueue_FailedDisplay_ContinuesWithNext()
        {
            LogAssert.Expect(LogType.Exception, new Regex("표시 오류"));
            _queue.Enqueue(_ => throw new InvalidOperationException("표시 오류"));
            _queue.Enqueue(Display("다음", UniTask.CompletedTask));

            Assert.That(_started, Is.EqualTo(new[] { "다음" }));
        }

        [Test]
        public void OnDisable_RunningAndPending_CancelsAll()
        {
            CancellationToken running = default;
            _queue.Enqueue(token =>
            {
                running = token;
                return UniTask.Never(token);
            });
            _queue.Enqueue(Display("대기", UniTask.CompletedTask));

            Invoke("OnDisable");

            Assert.That(running.IsCancellationRequested, Is.True);
            Assert.That(_started, Is.Empty);
        }

        [Test]
        public void OnEnable_StaleDisplayEndsLate_DoesNotAdvanceNewQueue()
        {
            // 취소를 무시하는 표시로 늦게 끝나는 이전 실행을 만든다.
            var stale = new UniTaskCompletionSource();
            _queue.Enqueue(Display("이전", stale.Task));
            Invoke("OnDisable");
            Invoke("OnEnable");

            var current = new UniTaskCompletionSource();
            _queue.Enqueue(Display("현재", current.Task));
            _queue.Enqueue(Display("다음", UniTask.CompletedTask));

            stale.TrySetResult();
            Assert.That(_started, Is.EqualTo(new[] { "이전", "현재" }));

            current.TrySetResult();
            Assert.That(_started, Is.EqualTo(new[] { "이전", "현재", "다음" }));
        }

        [Test]
        public void Enqueue_Disabled_WarnsAndIgnores()
        {
            Invoke("OnDisable");
            LogAssert.Expect(LogType.Warning, new Regex("HUD가 꺼져 있어"));

            _queue.Enqueue(Display("무시", UniTask.CompletedTask));

            Assert.That(_started, Is.Empty);
        }

        private Func<CancellationToken, UniTask> Display(string name, UniTask end)
        {
            return _ =>
            {
                _started.Add(name);
                return end;
            };
        }

        private void Invoke(string methodName)
        {
            typeof(BattleUiQueue).GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_queue, null);
        }
    }
}
