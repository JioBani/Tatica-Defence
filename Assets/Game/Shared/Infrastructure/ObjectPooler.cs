using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tatica.Shared.Infrastructure
{
    /// <summary>프리팹마다 만든 객체를 보관했다가 다시 꺼내 준다. 씬과 함께 생기고 사라진다.</summary>
    public class ObjectPooler : MonoBehaviour
    {
        [SerializeField] private Transform poolParent;

        private readonly Dictionary<GameObject, Pool> _pools = new();

        private Action<GameObject> _connect;

        /// <summary>새로 만든 객체에 이 씬의 의존성을 연결할 동작을 정한다. 객체의 Awake보다 먼저 한 번 불린다.</summary>
        public void SetConnection(Action<GameObject> connect)
        {
            _connect = connect ?? throw new ArgumentNullException(nameof(connect));
        }

        public GameObject Spawn(GameObject prefab, Transform parent, Vector2? position = null)
        {
            GameObject target = Take(prefab, parent);
            if (position.HasValue)
            {
                target.transform.position = position.Value;
            }

            target.SetActive(true);
            return target;
        }

        public GameObject SpawnUI(GameObject prefab, RectTransform parent, Vector2 anchoredPosition)
        {
            GameObject target = Take(prefab, parent);
            ((RectTransform)target.transform).anchoredPosition = anchoredPosition;
            target.SetActive(true);
            return target;
        }

        public void DeSpawn(Poolable poolable)
        {
            if (poolable.Pooler != this)
            {
                Debug.LogError($"[ObjectPooler] '{poolable.name}'은 이 풀에서 꺼낸 객체가 아니어서 돌려받지 않는다.", poolable);
            }
            else
            {
                poolable.gameObject.SetActive(false);
                poolable.transform.SetParent(poolable.Home);
                poolable.transform.position = poolable.Home.position;
            }
        }

        private GameObject Take(GameObject prefab, Transform parent)
        {
            if (!_pools.TryGetValue(prefab, out Pool pool))
            {
                pool = new Pool(CreateHome(prefab));
                _pools.Add(prefab, pool);
            }

            GameObject target = pool.Objects.Find(pooled => !pooled.activeSelf);
            if (target == null)
            {
                target = Create(prefab, pool);
            }

            target.transform.SetParent(parent);
            return target;
        }

        /// <summary>보관 위치를 꺼 두어 새 객체의 Awake가 의존성을 연결하기 전에 실행되지 않게 한다.</summary>
        private Transform CreateHome(GameObject prefab)
        {
            var home = new GameObject(prefab.name);
            home.SetActive(false);
            home.transform.position = poolParent.position;
            home.transform.SetParent(poolParent);
            return home.transform;
        }

        private GameObject Create(GameObject prefab, Pool pool)
        {
            GameObject target = Instantiate(prefab, pool.Home, true);

            // 연결하다 실패해도 꺼진 채 풀에 남지 않도록 연결을 마친 뒤에 보관 목록에 넣는다.
            try
            {
                target.SetActive(false);
                target.GetComponent<Poolable>().SetHome(this, pool.Home);
                _connect?.Invoke(target);
            }
            catch
            {
                Destroy(target);
                throw;
            }

            pool.Objects.Add(target);
            return target;
        }

        private sealed class Pool
        {
            public Pool(Transform home)
            {
                Home = home;
            }

            public Transform Home { get; }

            public List<GameObject> Objects { get; } = new();
        }
    }
}
