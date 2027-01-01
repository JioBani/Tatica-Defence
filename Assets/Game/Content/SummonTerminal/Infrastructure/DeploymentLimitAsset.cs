using System;
using System.Linq;
using UnityEngine;

namespace Tatica.Content.SummonTerminal.Infrastructure
{
    /// <summary>배치 상한표의 제작 원본. 실행 코드는 CreateDefinition으로 만든 정의를 읽는다.</summary>
    [CreateAssetMenu(menuName = "GameConfig/DeploymentLimitAsset")]
    public class DeploymentLimitAsset : ScriptableObject
    {
        [Tooltip("초기 배치 상한")]
        public int initialPlacementLimit = 3;

        [Tooltip("인덱스 순서대로 레벨업. 배치 상한과 비용을 정의")]
        public LevelUpEntry[] levelUpTable;

        /// <summary>현재 입력값을 복사한 정의를 만든다.</summary>
        public DeploymentLimitDefinition CreateDefinition()
        {
            return new DeploymentLimitDefinition(
                initialPlacementLimit, levelUpTable?.Select(entry => new DeploymentLimitStep(entry.placementLimit, entry.cost)));
        }

        [Serializable]
        public struct LevelUpEntry
        {
            [Tooltip("레벨업 후 배치 상한")]
            public int placementLimit;

            [Tooltip("레벨업 비용 (마나)")]
            public int cost;
        }
    }
}
