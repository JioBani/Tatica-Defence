using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Content.Units.Infrastructure;
using UnityEngine;

namespace Tatica.Content.Battlefields.Infrastructure
{
    /// <summary>전장과 웨이브의 제작 원본. 실행 코드는 CreateDefinition으로 만든 정의를 읽고, 침략자의 외형은 출전 구성 에셋에서 찾는다.</summary>
    [CreateAssetMenu(menuName = "Battlefields/BattlefieldAsset", fileName = "BattlefieldAsset")]
    public class BattlefieldAsset : ScriptableObject
    {
        [Header("전선 정보")]
        [Tooltip("전선 이름")]
        [SerializeField] private string battlefrontName;
        public string BattlefrontName => battlefrontName;

        [Header("전장 정보")]
        [Tooltip("전장 타입")]
        [SerializeField] private BattlefieldType battlefieldType;
        public BattlefieldType BattlefieldType => battlefieldType;

        [Tooltip("전장 이름")]
        [SerializeField] private string battlefieldName;
        public string BattlefieldName => battlefieldName;

        [Tooltip("전장 아이디")]
        [SerializeField] private int battlefieldId;
        public int BattlefieldId => battlefieldId;

        [Tooltip("전장 순서 (전선 내에서의 순서)")]
        [SerializeField] private int battlefieldIndex;
        public int BattlefieldIndex => battlefieldIndex;

        [Header("라운드 정보")]
        [Tooltip("최대 라운드 수")]
        [SerializeField] private int maxRoundCount;
        public int MaxRoundCount => maxRoundCount;

        [Tooltip("정규 라운드 데이터 목록")]
        [SerializeField] private List<RoundRecord> rounds = new List<RoundRecord>();

        [Header("엑스트라 라운드 정보")]
        [Tooltip("정규 클리어 후 이어지는 엑스트라(끝없는 연장) 라운드 구성")]
        [SerializeField] private ExtraRoundRecord extraRounds = new ExtraRoundRecord();

        [Header("보상 정보")]
        [Tooltip("전장 클리어 보상")]
        [SerializeField] private RewardRecord reward;

        /// <summary>현재 입력값을 복사한 정의를 만든다. 입력이 잘못됐으면 에셋 이름과 위치를 담은 예외를 던진다.</summary>
        public BattlefieldDefinition CreateDefinition()
        {
            return new BattlefieldDefinition(
                battlefieldId,
                battlefieldName,
                rounds.Select((round, index) => Convert($"{index + 1}번째 라운드", round.CreateDefinition)),
                Convert("엑스트라 라운드", extraRounds.CreateDefinition),
                reward?.CreateDefinition());
        }

        /// <summary>정의에 나오는 침략자의 UnitDefinition.Id로 출전 구성을 찾는 표를 만든다. 서로 다른 출전 구성이 같은 Id를 쓰면 예외를 던진다.</summary>
        public IReadOnlyDictionary<int, UnitLoadoutAsset> CreateInvaderLoadouts()
        {
            var loadouts = new Dictionary<int, UnitLoadoutAsset>();
            foreach (SpawnEntryRecord entry in rounds.Append(extraRounds.baseRound).SelectMany(round => round.spawnEntries))
            {
                int id = entry.aggressor.Unit.ID;
                if (!loadouts.TryAdd(id, entry.aggressor) && loadouts[id] != entry.aggressor)
                {
                    throw new InvalidOperationException(
                        $"전장 에셋 '{name}'의 침략자 '{loadouts[id].name}'과 '{entry.aggressor.name}'이 같은 유닛 ID {id}을 쓴다.");
                }
            }
            return loadouts;
        }

        private T Convert<T>(string label, Func<T> create)
        {
            try
            {
                return create();
            }
            catch (ArgumentException error)
            {
                throw new InvalidOperationException($"전장 에셋 '{name}'의 {label} 설정이 잘못됐다. {error.Message}", error);
            }
        }
    }
}
