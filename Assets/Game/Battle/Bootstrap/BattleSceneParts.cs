using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>한 전장 씬에 놓인 컴포넌트를 찾는다. 꺼져 있는 객체도 포함한다.</summary>
    internal sealed class BattleSceneParts
    {
        private readonly Scene _scene;
        private readonly GameObject[] _roots;

        public BattleSceneParts(Scene scene)
        {
            _scene = scene;
            _roots = scene.GetRootGameObjects();
        }

        /// <summary>씬에 하나만 있어야 하는 컴포넌트. 없거나 둘 이상이면 예외를 던진다.</summary>
        public T GetSingle<T>()
        {
            List<T> found = GetAll<T>();
            if (found.Count != 1)
            {
                throw new InvalidOperationException(
                    $"[BattleBootstrap] '{_scene.name}' 씬에는 {typeof(T).Name}이 하나 있어야 하는데 {found.Count}개 있다.");
            }
            return found[0];
        }

        public List<T> GetAll<T>()
        {
            var found = new List<T>();
            foreach (GameObject root in _roots)
            {
                found.AddRange(root.GetComponentsInChildren<T>(true));
            }
            return found;
        }

        /// <summary>조립이나 첫 정비에 실패한 전장이 일부만 준비된 채 진행되지 않도록 씬 전체를 끈다.</summary>
        public void Deactivate()
        {
            foreach (GameObject root in _roots)
            {
                root.SetActive(false);
            }
        }
    }
}
