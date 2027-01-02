using System;
using NUnit.Framework;
using Tatica.Shared;

namespace Tests.Editor
{
    public class EventBusTests
    {
        private struct TestEvent : IGameEvent
        {
            public readonly int Value;
            public TestEvent(int value) => Value = value;
        }

        private struct OtherEvent : IGameEvent { }

        private EventBus _events;

        [SetUp]
        public void SetUp()
        {
            _events = new EventBus();
        }

        // ── Subscribe & Publish ──

        [Test]
        public void Publish_DeliversEventToSubscriber()
        {
            int received = 0;
            _events.Subscribe<TestEvent>(evt => received = evt.Value);

            _events.Publish(new TestEvent(42));

            Assert.AreEqual(42, received);
        }

        [Test]
        public void Publish_MultipleSubscribers_AllReceive()
        {
            int count1 = 0, count2 = 0;
            _events.Subscribe<TestEvent>(_ => count1++);
            _events.Subscribe<TestEvent>(_ => count2++);

            _events.Publish(new TestEvent(1));

            Assert.AreEqual(1, count1);
            Assert.AreEqual(1, count2);
        }

        [Test]
        public void Publish_NoSubscribers_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => _events.Publish(new OtherEvent()));
        }

        [Test]
        public void Publish_OtherBus_DoesNotDeliver()
        {
            int callCount = 0;
            _events.Subscribe<TestEvent>(_ => callCount++);

            new EventBus().Publish(new TestEvent(1));

            Assert.AreEqual(0, callCount);
        }

        // ── Unsubscribe ──

        [Test]
        public void Unsubscribe_StopsDelivery()
        {
            int callCount = 0;
            void Handler(TestEvent evt) => callCount++;
            _events.Subscribe<TestEvent>(Handler);
            _events.Unsubscribe<TestEvent>(Handler);

            _events.Publish(new TestEvent(1));

            Assert.AreEqual(0, callCount);
        }

        [Test]
        public void Unsubscribe_OnlyRemovesTargetHandler()
        {
            int count1 = 0, count2 = 0;
            void Handler1(TestEvent evt) => count1++;
            void Handler2(TestEvent evt) => count2++;
            _events.Subscribe<TestEvent>(Handler1);
            _events.Subscribe<TestEvent>(Handler2);
            _events.Unsubscribe<TestEvent>(Handler1);

            _events.Publish(new TestEvent(1));

            Assert.AreEqual(0, count1);
            Assert.AreEqual(1, count2);
        }

        [Test]
        public void Dispose_RepeatedCall_EndsOnlyItsOwnSubscription()
        {
            int callCount = 0;
            void Handler(TestEvent evt) => callCount++;
            IDisposable first = _events.Subscribe<TestEvent>(Handler);
            first.Dispose();
            IDisposable second = _events.Subscribe<TestEvent>(Handler);

            first.Dispose();
            _events.Publish(new TestEvent(1));
            Assert.AreEqual(1, callCount);

            second.Dispose();
            _events.Publish(new TestEvent(1));
            Assert.AreEqual(1, callCount);
        }

        [Test]
        public void Unsubscribe_NonExistentHandler_DoesNotThrow()
        {
            void Handler(TestEvent evt) { }
            Assert.DoesNotThrow(() => _events.Unsubscribe<TestEvent>(Handler));
        }
    }
}
