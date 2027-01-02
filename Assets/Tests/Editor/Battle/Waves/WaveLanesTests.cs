using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tatica.Battle.Waves.Application;

namespace Tatica.Tests.Editor.Battle.Waves
{
    /// <summary>정해 둔 난수로 침략자가 설 레인을 확인한다.</summary>
    public class WaveLanesTests
    {
        private const int LaneCount = 4;

        [Test]
        public void Pick_FixedRandom_ReturnsShuffledLanes()
        {
            // 0123에서 3번과 0번을 바꿔 3120, 2번과 1번을 바꿔 3210, 마지막은 제자리.
            var picks = new Queue<int>(new[] { 0, 1, 1 });

            Assert.That(new WaveLanes(_ => picks.Dequeue()).Pick(LaneCount, LaneCount), Is.EqualTo(new[] { 3, 2, 1, 0 }));
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(LaneCount)]
        public void Pick_WithinLaneCount_ReturnsDistinctLanes(int count)
        {
            IReadOnlyList<int> lanes = new WaveLanes(_ => 0).Pick(LaneCount, count);

            Assert.That(lanes.Count, Is.EqualTo(count));
            Assert.That(lanes, Is.Unique);
            Assert.That(lanes, Is.SubsetOf(Enumerable.Range(0, LaneCount)));
        }

        [Test]
        public void Pick_MoreThanLanes_ThrowsBeforeUsingRandom()
        {
            int requestCount = 0;
            var lanes = new WaveLanes(_ =>
            {
                requestCount++;
                return 0;
            });

            Assert.That(() => lanes.Pick(LaneCount, LaneCount + 1), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(requestCount, Is.Zero);
        }

        [TestCase(1)]
        [TestCase(4)]
        public void Pick_AnyCount_UsesSameRandomRequests(int count)
        {
            var requests = new List<int>();
            var lanes = new WaveLanes(range =>
            {
                requests.Add(range);
                return 0;
            });

            lanes.Pick(LaneCount, count);

            Assert.That(requests, Is.EqualTo(new[] { 4, 3, 2 }));
        }
    }
}
