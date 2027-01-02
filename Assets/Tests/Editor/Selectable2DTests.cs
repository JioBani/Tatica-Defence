using NUnit.Framework;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Tests.Editor
{
    public class Selectable2DTests
    {
        private GameObject _go;
        private Selectable2D _selectable;
        private EventBus _events;

        [SetUp]
        public void SetUp()
        {
            _events = new EventBus();
            _go = new GameObject("TestSelectable");
            _selectable = _go.AddComponent<Selectable2D>();
            _selectable.SetDependencies(_events);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        // ── Left click ──

        [Test]
        public void LeftClick_PublishesEventWithCorrectGameObject()
        {
            OnObjectSelectedEvent? received = null;
            void Handler(OnObjectSelectedEvent evt) => received = evt;
            _events.Subscribe<OnObjectSelectedEvent>(Handler);

            try
            {
                var eventData = new PointerEventData(null)
                    { button = PointerEventData.InputButton.Left };
                _selectable.OnPointerClick(eventData);

                Assert.IsTrue(received.HasValue, "Event should be published");
                Assert.AreEqual(_go, received.Value.SelectedObject);
            }
            finally
            {
                _events.Unsubscribe<OnObjectSelectedEvent>(Handler);
            }
        }

        [Test]
        public void LeftClick_PublishesEventWithScreenPosition()
        {
            OnObjectSelectedEvent? received = null;
            void Handler(OnObjectSelectedEvent evt) => received = evt;
            _events.Subscribe<OnObjectSelectedEvent>(Handler);

            try
            {
                var clickPos = new Vector2(200f, 150f);
                var eventData = new PointerEventData(null)
                    { button = PointerEventData.InputButton.Left, pressPosition = clickPos, position = clickPos };
                _selectable.OnPointerClick(eventData);

                Assert.IsTrue(received.HasValue);
                Assert.AreEqual(clickPos, received.Value.ScreenPosition);
            }
            finally
            {
                _events.Unsubscribe<OnObjectSelectedEvent>(Handler);
            }
        }

        // ── Non-left clicks ──

        [Test]
        public void RightClick_DoesNotPublishEvent()
        {
            bool received = false;
            void Handler(OnObjectSelectedEvent evt) => received = true;
            _events.Subscribe<OnObjectSelectedEvent>(Handler);

            try
            {
                var eventData = new PointerEventData(null)
                    { button = PointerEventData.InputButton.Right };
                _selectable.OnPointerClick(eventData);

                Assert.IsFalse(received);
            }
            finally
            {
                _events.Unsubscribe<OnObjectSelectedEvent>(Handler);
            }
        }

        [Test]
        public void MiddleClick_DoesNotPublishEvent()
        {
            bool received = false;
            void Handler(OnObjectSelectedEvent evt) => received = true;
            _events.Subscribe<OnObjectSelectedEvent>(Handler);

            try
            {
                var eventData = new PointerEventData(null)
                    { button = PointerEventData.InputButton.Middle };
                _selectable.OnPointerClick(eventData);

                Assert.IsFalse(received);
            }
            finally
            {
                _events.Unsubscribe<OnObjectSelectedEvent>(Handler);
            }
        }

        // ── Drag guard ──

        [Test]
        public void DragThenRelease_DoesNotPublishEvent()
        {
            bool received = false;
            void Handler(OnObjectSelectedEvent evt) => received = true;
            _events.Subscribe<OnObjectSelectedEvent>(Handler);

            try
            {
                // pressPosition과 position 차이가 임계값(10px)을 초과
                var eventData = new PointerEventData(null)
                {
                    button = PointerEventData.InputButton.Left,
                    pressPosition = new Vector2(100f, 100f),
                    position = new Vector2(200f, 200f)
                };
                _selectable.OnPointerClick(eventData);

                Assert.IsFalse(received, "Event should not be published after drag");
            }
            finally
            {
                _events.Unsubscribe<OnObjectSelectedEvent>(Handler);
            }
        }

        [Test]
        public void SmallMovement_StillPublishesEvent()
        {
            OnObjectSelectedEvent? received = null;
            void Handler(OnObjectSelectedEvent evt) => received = evt;
            _events.Subscribe<OnObjectSelectedEvent>(Handler);

            try
            {
                // pressPosition과 position 차이가 임계값(10px) 이내
                var eventData = new PointerEventData(null)
                {
                    button = PointerEventData.InputButton.Left,
                    pressPosition = new Vector2(100f, 100f),
                    position = new Vector2(105f, 103f)
                };
                _selectable.OnPointerClick(eventData);

                Assert.IsTrue(received.HasValue, "Event should be published for small movement");
                Assert.AreEqual(_go, received.Value.SelectedObject);
            }
            finally
            {
                _events.Unsubscribe<OnObjectSelectedEvent>(Handler);
            }
        }

        // ── Multiple instances ──

        [Test]
        public void MultipleSelectables_EachPublishOwnGameObject()
        {
            var go2 = new GameObject("TestSelectable2");
            var selectable2 = go2.AddComponent<Selectable2D>();
            selectable2.SetDependencies(_events);

            GameObject lastReceived = null;
            void Handler(OnObjectSelectedEvent evt) => lastReceived = evt.SelectedObject;
            _events.Subscribe<OnObjectSelectedEvent>(Handler);

            try
            {
                var eventData = new PointerEventData(null)
                    { button = PointerEventData.InputButton.Left };

                _selectable.OnPointerClick(eventData);
                Assert.AreEqual(_go, lastReceived);

                selectable2.OnPointerClick(eventData);
                Assert.AreEqual(go2, lastReceived);
            }
            finally
            {
                _events.Unsubscribe<OnObjectSelectedEvent>(Handler);
                Object.DestroyImmediate(go2);
            }
        }
    }
}
