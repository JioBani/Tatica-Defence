using System;
using System.Linq;
using UnityEngine;

namespace Tatica.Content.SummonTerminal.Infrastructure
{
    /// <summary>
    /// 배치 레벨별 성급 등장 확률의 제작 원본. 실행 코드는 CreateTable로 만든 정의를 읽는다.
    /// 1성 확률은 (1 - twoStarRate - threeStarRate)로 암묵 결정된다.
    /// </summary>
    [CreateAssetMenu(menuName = "GameConfig/StarRateAsset")]
    public class StarRateAsset : ScriptableObject
    {
        [Tooltip("레벨별 성급 등장 확률. level 오름차순으로 정렬한다.")]
        public Entry[] entries;

        /// <summary>현재 입력값을 복사한 정의를 만든다.</summary>
        public StarRateTable CreateTable()
        {
            return new StarRateTable(entries.Select(entry => new StarRate(entry.level, entry.twoStarRate, entry.threeStarRate)));
        }

        [Serializable]
        public struct Entry
        {
            [Tooltip("배치 상한 레벨")]
            public int level;

            [Tooltip("2성 등장 확률 (0~1)")]
            [Range(0f, 1f)]
            public float twoStarRate;

            [Tooltip("3성 등장 확률 (0~1)")]
            [Range(0f, 1f)]
            public float threeStarRate;
        }
    }
}
