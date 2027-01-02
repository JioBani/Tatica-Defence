using System;
using UnityEngine;

namespace Tatica.Content.Battlefields.Infrastructure
{
    /// <summary>전장 클리어 보상을 입력하는 항목.</summary>
    [Serializable]
    public class RewardRecord
    {
        [Tooltip("마나 보상")]
        public int mana;

        [Tooltip("경험치 보상")]
        public int experience;

        // TODO: 아이템 보상 등 추가 필요시 확장

        public RewardDefinition CreateDefinition()
        {
            return new RewardDefinition(mana, experience);
        }
    }
}
