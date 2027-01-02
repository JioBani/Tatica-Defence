using UnityEngine;

namespace Tatica.Shared.Infrastructure
{
    /// <summary>풀에서 꺼낸 객체. 자신을 만든 풀을 기억해 그 풀로 돌아간다.</summary>
    public class Poolable : MonoBehaviour
    {
        public ObjectPooler Pooler { get; private set; }

        /// <summary>풀에 있는 동안의 부모.</summary>
        public Transform Home { get; private set; }

        /// <summary>풀이 객체를 만들 때 한 번 부른다.</summary>
        public void SetHome(ObjectPooler pooler, Transform home)
        {
            Pooler = pooler;
            Home = home;
        }

        public void DeSpawn()
        {
            Pooler.DeSpawn(this);
        }
    }
}
