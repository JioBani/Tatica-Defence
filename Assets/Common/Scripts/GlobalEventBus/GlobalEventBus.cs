using System;
using System.Collections.Generic;

namespace Common.Scripts.GlobalEventBus
{
    public interface IGameEvent { }

    public static class GlobalEventBus
    {
        private static readonly Dictionary<Type, Delegate> Handlers = new();

        /// <summary>
        /// 구독하고 그 구독만 끝내는 핸들을 돌려준다. 소유자는 수명이 끝날 때 핸들을 Dispose한다.
        /// 핸들을 쓰지 않는 기존 호출자는 같은 핸들러로 Unsubscribe를 호출한다.
        /// </summary>
        public static IDisposable Subscribe<T>(Action<T> handler) where T : struct, IGameEvent
        {
            var type = typeof(T);
            if (Handlers.TryGetValue(type, out var existing))
            {
                Handlers[type] = (Action<T>)existing + handler;
            }
            else
            {
                Handlers[type] = handler;
            }

            return new Subscription<T>(handler);
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : struct, IGameEvent
        {
            var type = typeof(T);
            if (Handlers.TryGetValue(type, out var existing))
            {
                var current = (Action<T>)existing;
                current -= handler;

                if (current == null)
                    Handlers.Remove(type);
                else
                    Handlers[type] = current;
            }
        }

        public static void Publish<T>(T evt) where T : struct, IGameEvent
        {
            var type = typeof(T);
            if (Handlers.TryGetValue(type, out var existing))
            {
                ((Action<T>)existing)?.Invoke(evt);
            }
        }

        private sealed class Subscription<T> : IDisposable where T : struct, IGameEvent
        {
            private Action<T> _handler;

            public Subscription(Action<T> handler)
            {
                _handler = handler;
            }

            public void Dispose()
            {
                // 두 번 해제해도 같은 핸들러로 새로 만든 구독을 지우지 않게 한다.
                Action<T> handler = _handler;
                _handler = null;
                if (handler != null)
                {
                    Unsubscribe(handler);
                }
            }
        }
    }
}
