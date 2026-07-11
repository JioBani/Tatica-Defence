using System;
using System.Collections.Generic;
using NUnit.Framework;
using Scenes.Battle.Feature.Units.Attackers;
using UnityEngine;

namespace Tests.Editor
{
    public class NearestTargetSelectorTests
    {
        private NearestTargetSelector _selector;

        [SetUp]
        public void SetUp()
        {
            _selector = new NearestTargetSelector();
        }

        // TC-001 (DoD-S1 정상 흐름): 복수 후보 중 최근접 반환 — 목록 첫 번째(진입 순서)가 아닌 거리 기준임을 증명
        [Test]
        public void Test_TC001_SelectsNearestFromMultipleCandidates()
        {
            var origin = Vector2.zero;
            var firstEntered = new FakeCandidate(new Vector2(3f, 0f)); // 목록 첫 번째지만 원거리
            var nearestCandidate = new FakeCandidate(new Vector2(1f, 0f));
            var middleCandidate = new FakeCandidate(new Vector2(2f, 0f));
            var candidates = new List<FakeCandidate> { firstEntered, nearestCandidate, middleCandidate };

            var result = _selector.SelectNearest(origin, candidates, c => c.Position);

            Assert.That(result, Is.EqualTo(nearestCandidate));
        }

        // TC-002 (DoD-S1 대안 흐름): 단일 후보이면 그 후보 반환
        [Test]
        public void Test_TC002_ReturnsSingleCandidateWhenOnlyOne()
        {
            var origin = Vector2.zero;
            var onlyCandidate = new FakeCandidate(new Vector2(5f, 0f));
            var candidates = new List<FakeCandidate> { onlyCandidate };

            var result = _selector.SelectNearest(origin, candidates, c => c.Position);

            Assert.That(result, Is.EqualTo(onlyCandidate));
        }

        // TC-003 (DoD-S1 예외 흐름): 빈 후보 목록이면 null 반환
        [Test]
        public void Test_TC003_ReturnsNullWhenCandidatesIsEmpty()
        {
            var origin = Vector2.zero;
            var candidates = new List<FakeCandidate>();

            var result = _selector.SelectNearest(origin, candidates, c => c.Position);

            Assert.That(result, Is.Null);
        }

        // TC-004 (DoD-S1 결정 테이블): 동거리 동점이면 먼저 놓인 후보 반환 (결정적 tie-break)
        [Test]
        public void Test_TC004_ReturnFirstCandidateOnEqualDistance()
        {
            var origin = Vector2.zero;
            var firstCandidate = new FakeCandidate(new Vector2(1f, 0f));  // sqrDistance 1
            var secondCandidate = new FakeCandidate(new Vector2(-1f, 0f)); // sqrDistance 1 (동거리)
            var candidates = new List<FakeCandidate> { firstCandidate, secondCandidate };

            var result = _selector.SelectNearest(origin, candidates, c => c.Position);

            Assert.That(result, Is.EqualTo(firstCandidate));
        }

        // TC-005 (계약): null 원소 포함 시 ArgumentException (조용한 스킵 아님)
        [Test]
        public void Test_TC005_ThrowsArgumentException_WhenNullCandidatePresent()
        {
            var origin = Vector2.zero;
            var candidates = new List<FakeCandidate> { new FakeCandidate(Vector2.one), null };

            Assert.That(
                () => _selector.SelectNearest(origin, candidates, c => c.Position),
                Throws.TypeOf<ArgumentException>());
        }

        // TC-006 (DoD-S2): 다운 후보 제거 후 남은 후보 중 다음 최근접 반환
        [Test]
        public void Test_TC006_SelectsNextNearestAfterDownedCandidateRemoved()
        {
            // Attacker가 다운된 최근접 후보(거리1)를 목록에서 제거한 이후 상태를 시뮬레이션한다.
            var origin = Vector2.zero;
            var farRemaining = new FakeCandidate(new Vector2(3f, 0f)); // 거리 3
            var nearRemaining = new FakeCandidate(new Vector2(2f, 0f)); // 거리 2 (다음 최근접)
            var remainingAfterDowned = new List<FakeCandidate> { farRemaining, nearRemaining };

            var result = _selector.SelectNearest(origin, remainingAfterDowned, c => c.Position);

            Assert.That(result, Is.EqualTo(nearRemaining));
        }

        // TC-007 (체크리스트3): 타겟 이탈 후 남은 후보 중 최근접 재선정 (공통 선정 기준 동일 적용)
        [Test]
        public void Test_TC007_SelectsNearestFromRemainingAfterTargetExited()
        {
            // Attacker가 이탈한 타겟을 제거한 이후 남은 후보 목록을 시뮬레이션한다.
            var origin = Vector2.zero;
            var farRemaining = new FakeCandidate(new Vector2(4f, 0f)); // 거리 4
            var nearRemaining = new FakeCandidate(new Vector2(2f, 0f)); // 거리 2 (최근접)
            var remainingAfterExit = new List<FakeCandidate> { farRemaining, nearRemaining };

            var result = _selector.SelectNearest(origin, remainingAfterExit, c => c.Position);

            Assert.That(result, Is.EqualTo(nearRemaining));
        }

        private class FakeCandidate
        {
            public Vector2 Position { get; }

            public FakeCandidate(Vector2 position) => Position = position;
        }
    }
}
