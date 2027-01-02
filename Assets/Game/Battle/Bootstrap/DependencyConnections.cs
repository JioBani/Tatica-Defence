using System;
using System.Collections.Generic;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>
    /// 이 전장이 제공하는 계약을 IDependencyReceiver로 받는 컴포넌트에 연결한다. 받는 쪽의 구체 타입은 알지 않는다.
    /// 제공한 계약을 다시 꺼내는 기능은 두지 않아, 무엇을 쓰는지는 받는 컴포넌트의 선언에 드러난다.
    /// </summary>
    public sealed class DependencyConnections
    {
        private readonly HashSet<Type> _contracts = new HashSet<Type>();
        private readonly List<Action<MonoBehaviour>> _connections = new List<Action<MonoBehaviour>>();

        /// <summary>계약 하나를 제공한다. 형식 인자를 적어 구현이 아닌 계약으로 제공한다.</summary>
        public void Provide<T>(T dependency) where T : class
        {
            if (dependency == null)
            {
                throw new ArgumentNullException(nameof(dependency), $"{typeof(T).Name}의 구현이 없다.");
            }
            if (!_contracts.Add(typeof(T)))
            {
                throw new InvalidOperationException($"{typeof(T).Name}을 두 번 제공했다.");
            }

            _connections.Add(component =>
            {
                if (component is IDependencyReceiver<T> receiver)
                {
                    receiver.SetDependency(dependency);
                }
            });
        }

        /// <summary>오브젝트와 모든 자식에 연결한다. 꺼져 있는 것도 포함하며 오브젝트마다 한 번만 부른다.</summary>
        public void Connect(GameObject root)
        {
            foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                foreach (Action<MonoBehaviour> connect in _connections)
                {
                    connect(component);
                }
            }
        }
    }
}
