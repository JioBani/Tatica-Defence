using UnityEngine;

namespace Tatica.Shared.Infrastructure
{
    // 씬에 하나만 존재하는 전역 접근 싱글톤 베이스
    public abstract class SceneSingleton<T> : MonoBehaviour where T : Component
    {
        static T _instance;
        static bool _quitting;

        // 전역 접근 진입점
        public static T Instance
        {
            get
            {
                if (_quitting) return null;

                // 이미 캐시되어 있으면 반환
                if (_instance != null) return _instance;

                _instance = FindFirstObjectByType<T>(FindObjectsInactive.Exclude);

                return _instance;
            }
        }

        // 씬과 함께 사라진다. 다음 전장이 이전 씬의 객체를 이어받지 않도록 씬을 넘어 유지하는 선택지를 두지 않는다.
        protected virtual void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Debug.LogWarning($"{typeof(T).Name} duplicate detected. Destroying {name}.");
                Destroy(gameObject);
                return;
            }
            _instance = this as T;

            OnAwakeSingleton(); // 파생 클래스 초기화 훅
        }

        protected virtual void OnApplicationQuit() { _quitting = true; }
        protected virtual void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        protected virtual void OnAwakeSingleton() { }
    }
}
