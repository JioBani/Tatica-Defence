using System;
using System.Collections.Generic;

namespace Tatica.Shared
{
    public interface IGameEvent { }

    /// <summary>한 전장 안에서 일어난 일을 알린다. 전장마다 새로 만들어 이전 전장의 구독이 다음 전장에 남지 않게 한다.</summary>
    public sealed class EventBus
    {
        private readonly Dictionary<Type, Delegate> _handlers = new();

        /// <summary>
        /// 구독하고 그 구독만 끝내는 핸들을 돌려준다. 소유자는 수명이 끝날 때 핸들을 Dispose하거나 같은 핸들러로 Unsubscribe를 호출한다.
        /// </summary>
        public IDisposable Subscribe<T>(Action<T> handler) where T : struct, IGameEvent
        {
            Type type = typeof(T);
            _handlers.TryGetValue(type, out Delegate existing);
            _handlers[type] = (Action<T>)existing + handler;
            return new Subscription<T>(this, handler);
        }

        public void Unsubscribe<T>(Action<T> handler) where T : struct, IGameEvent
        {
            Type type = typeof(T);
            if (_handlers.TryGetValue(type, out Delegate existing))
            {
                Action<T> remaining = (Action<T>)existing - handler;
                if (remaining == null)
                {
                    _handlers.Remove(type);
                }
                else
                {
                    _handlers[type] = remaining;
                }
            }
        }

        public void Publish<T>(T evt) where T : struct, IGameEvent
        {
            if (_handlers.TryGetValue(typeof(T), out Delegate existing))
            {
                ((Action<T>)existing).Invoke(evt);
            }
        }

        private sealed class Subscription<T> : IDisposable where T : struct, IGameEvent
        {
            private readonly EventBus _bus;
            private Action<T> _handler;

            public Subscription(EventBus bus, Action<T> handler)
            {
                _bus = bus;
                _handler = handler;
            }

            public void Dispose()
            {
                // 두 번 해제해도 같은 핸들러로 새로 만든 구독을 지우지 않게 한다.
                Action<T> handler = _handler;
                _handler = null;
                if (handler != null)
                {
                    _bus.Unsubscribe(handler);
                }
            }
        }
    }
}
