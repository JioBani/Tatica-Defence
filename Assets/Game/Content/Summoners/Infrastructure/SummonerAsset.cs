using System;
using System.Linq;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Content.Summoners.Infrastructure
{
    /// <summary>소환술사의 정체성과 소유 시너지, 소환수 풀을 정의한다.</summary>
    [CreateAssetMenu(menuName = "Summoners/SummonerAsset", fileName = "SummonerAsset", order = 0)]
    public class SummonerAsset : ScriptableObject
    {
        [Header("표시 정보 (Identity)")]
        [Tooltip("소환술사 ID")]
        [SerializeField] private int id;
        /// <summary>소환술사 식별 ID.</summary>
        public int ID => id;

        [Tooltip("게임 내에 표시될 소환술사 이름")]
        [SerializeField] private string displayName = "New Summoner";
        /// <summary>UI 표시명.</summary>
        public string DisplayName => displayName;

        [Tooltip("소환술사 설명")]
        [SerializeField] private string description;
        /// <summary>소환술사 설명.</summary>
        public string Description => description;

        [Tooltip("UI 등에서 사용할 소환술사 아이콘")]
        [SpritePreview(80)]
        [SerializeField] private Sprite icon;
        /// <summary>UI 아이콘.</summary>
        public Sprite Icon => icon;

        [Tooltip("일러스트")]
        [SpritePreview(180)]
        [SerializeField] private Sprite illustration;
        /// <summary>일러스트.</summary>
        public Sprite Illustration => illustration;

        [Header("시너지")]
        [Tooltip("이 소환술사가 소유하는 시너지")]
        [SerializeField] private SynergyAsset summonerEffect;
        /// <summary>이 소환술사가 소유하는 시너지.</summary>
        public SynergyAsset SummonerEffect => summonerEffect;

        [Header("소환수 풀")]
        [Tooltip("이 소환술사가 소환할 수 있는 소환수 목록 (8체)")]
        [SerializeField] private UnitLoadoutAsset[] summonPool;
        /// <summary>이 소환술사가 소환할 수 있는 소환수 목록.</summary>
        public UnitLoadoutAsset[] SummonPool => summonPool;

        /// <summary>현재 입력값을 복사한 정의를 만든다. 시너지나 소환수가 빠졌으면 에셋 이름을 담은 예외를 던진다.</summary>
        public SummonerDefinition CreateDefinition()
        {
            if (summonerEffect == null)
            {
                throw new InvalidOperationException($"소환술사 에셋 '{name}'에 시너지가 연결되지 않았다.");
            }
            if (summonPool == null || summonPool.Any(loadout => loadout == null || loadout.Unit == null))
            {
                throw new InvalidOperationException($"소환술사 에셋 '{name}'의 소환수 목록에 빈 항목이 있다.");
            }
            return new SummonerDefinition(id, displayName, summonerEffect.Id, summonPool.Select(loadout => loadout.Unit.ID));
        }
    }
}