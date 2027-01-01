using System;
using System.Collections.Generic;
using System.Linq;
using Common.Data.StatusEffects;
using Common.Scripts.SpritePreview;
using Tatica.Content.Synergies;
using UnityEngine;

namespace Common.Data.Synergies
{
    /// <summary>
    /// 개별 시너지를 정의하는 데이터. 시너지 이름, 설명, 종류, 티어별 상수를 포함한다.
    /// 동작 키로 찾은 시너지별 구현이 상수를 읽어 실제 효과를 적용한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Synergy/SynergyAsset", fileName = "SynergyAsset", order = 0)]
    public class SynergyAsset : ScriptableObject
    {
        [Header("표시 정보 (Identity)")]
        [Tooltip("시너지 ID")]
        [SerializeField] private SynergyId id;

        /// <summary>시너지 고유 ID</summary>
        public SynergyId Id => id;

        [Tooltip("시너지 이름")]
        [SerializeField] private string displayName;

        /// <summary>시너지 표시 이름</summary>
        public string DisplayName => displayName;

        [Tooltip("시너지 설명. @ConstantName@ 또는 @ConstantName*N@ 플레이스홀더를 사용하여 티어별 수치를 표시한다.")]
        [TextArea(3, 6)]
        [SerializeField] private string description;

        /// <summary>시너지 설명 (플레이스홀더 포함 원본)</summary>
        public string Description => description;

        [Tooltip("시너지 아이콘")]
        [SpritePreview(80)]
        [SerializeField] private Sprite icon;

        /// <summary>시너지 아이콘</summary>
        public Sprite Icon => icon;

        [Header("상태 효과")]
        [Tooltip("이 시너지가 부여하는 SSE의 정의 데이터")]
        [SerializeField] private StatusEffectAsset statusEffectDefinition;

        /// <summary>이 시너지가 부여하는 SSE의 정의 데이터</summary>
        public StatusEffectAsset StatusEffectDefinition => statusEffectDefinition;

        [Tooltip("시너지가 없는 소환수에게 거는 부수 효과의 정의 데이터. 부수 효과가 없는 시너지는 비워 둔다.")]
        [SerializeField] private StatusEffectAsset otherStatusEffectDefinition;

        /// <summary>시너지가 없는 소환수에게 거는 부수 효과의 정의 데이터. 부수 효과가 없으면 null이다.</summary>
        public StatusEffectAsset OtherStatusEffectDefinition => otherStatusEffectDefinition;

        [Header("시너지 설정")]
        [Tooltip("시너지 종류 (소환술사 효과 / 소환수 특성)")]
        [SerializeField] private SynergyType synergyType;

        /// <summary>시너지 종류</summary>
        public SynergyType SynergyType => synergyType;

        [Tooltip("실행 구현을 찾는 키. BattleSynergies에 등록한 값과 같아야 한다. 수치만 다른 시너지끼리는 같은 키를 쓴다.")]
        [SerializeField] private string behaviorId;

        [Tooltip("티어 목록. requiredCount 오름차순으로 설정한다.")]
        [SerializeField] private List<SynergyTier> tiers;

        /// <summary>티어 목록</summary>
        public IReadOnlyList<SynergyTier> Tiers => tiers;

        /// <summary>현재 입력값을 복사한 정의를 만든다. 입력이 잘못됐으면 에셋 이름과 이유를 담은 예외를 던진다.</summary>
        public SynergyDefinition CreateDefinition()
        {
            IEnumerable<int> requiredCounts = tiers == null
                ? Enumerable.Empty<int>()
                : tiers.Select(tier => tier.RequiredCount);
            try
            {
                return new SynergyDefinition((int)id, displayName, behaviorId, requiredCounts);
            }
            catch (ArgumentException error)
            {
                throw new InvalidOperationException($"시너지 에셋 '{name}'(ID {(int)id})의 설정이 잘못됐다. {error.Message}", error);
            }
        }
    }
}
