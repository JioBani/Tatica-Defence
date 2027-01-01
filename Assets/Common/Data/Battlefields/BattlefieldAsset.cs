using System;
using System.Collections.Generic;
using Common.Data.Units.UnitLoadOuts;
using Common.Scripts.SerializableTime;
using UnityEngine;

namespace Common.Data.Battlefields
{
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
        [SerializeField] private List<RoundDefinition> rounds = new List<RoundDefinition>();
        public IReadOnlyList<RoundDefinition> Rounds => rounds;

        [Header("엑스트라 라운드 정보")]
        [Tooltip("정규 클리어 후 이어지는 엑스트라(끝없는 연장) 라운드 구성")]
        [SerializeField] private ExtraRoundConfig extraRounds = new ExtraRoundConfig();
        public ExtraRoundConfig ExtraRounds => extraRounds;

        [Header("보상 정보")]
        [Tooltip("전장 클리어 보상")]
        [SerializeField] private RewardDefinition reward;
        public RewardDefinition Reward => reward;
    }

    public enum BattlefieldType
    {
        Normal,
        Elite,
        Boss
    }

    [Serializable]
    public class RoundDefinition
    {
        [Tooltip("라운드 순서")]
        public int roundIndex;

        [Tooltip("스폰 정보 목록")]
        public List<SpawnEntry> spawnEntries = new List<SpawnEntry>();
    }

    [Serializable]
    public class SpawnEntry
    {
        /// <summary>한 항목에서 한 번에 생성하는 침략자 수의 상한.</summary>
        public const int MaxSpawnCount = 4;

        [Tooltip("소환할 적 유닛")]
        public UnitLoadoutAsset aggressor;

        [Tooltip("소환 수")]
        [Min(1)] public int count = 1;

        /// <summary>상한을 적용한 실제 생성 수. 미리보기, 남은 수와 생성이 모두 이 값을 쓴다.</summary>
        public int SpawnCount => Math.Min(count, MaxSpawnCount);

        [Tooltip("소환 시간")]
        public SerializableTime spawnTime;

        /// <summary>침략자 성급. 같은 유닛이라도 성급이 다르면 프리뷰에서 별도 항목으로 표시된다.</summary>
        [Tooltip("침략자 성급 (1~3)")]
        [Range(1, 3)] public int star = 1;
    }

    // ─────────────────────────────────────────────
    // ExtraRoundConfig: 한 전장의 엑스트라(정규 클리어 후 끝없이 이어지는) 라운드 구성 정의.
    // 각 엑스트라 회차는 baseRound 구성으로 스폰되며, 회차 서수가 오를수록 난이도 배수가
    // 가팔라진다(배수 산식은 ExtraRoundDifficultyScaler 가 소유, 파라미터만 여기 데이터로 둔다).
    // ─────────────────────────────────────────────
    [Serializable]
    public class ExtraRoundConfig
    {
        [Tooltip("엑스트라 라운드 활성 여부. 비활성 전장은 정규 클리어 후 즉시 종료된다.")]
        public bool enabled;

        [Tooltip("엑스트라 각 회차가 스폰할 기본 라운드 구성")]
        public RoundDefinition baseRound = new RoundDefinition();

        /// <summary>엑스트라 첫 회차(서수 0)에 적용할 기본 난이도 비율. 0 이면 정규와 동일 강도에서 시작한다.</summary>
        [Tooltip("엑스트라 첫 회차의 기본 난이도 비율 (0 = 정규와 동일, 0.5 = +50%)")]
        [Min(0f)] public float baseDifficultyPercent = 0f;

        /// <summary>엑스트라 회차가 1 오를 때마다 누적 능력치 배율에 곱해지는 성장 계수(복리).</summary>
        [Tooltip("엑스트라 회차당 난이도 성장 계수 (1 초과, 클수록 가파름. 예: 1.5 = 매 회차 1.5배)")]
        [Min(1f)] public float difficultyGrowthPerRound = 1.5f;
    }

    [Serializable]
    public class RewardDefinition
    {
        [Tooltip("마나 보상")]
        public int mana;

        [Tooltip("경험치 보상")]
        public int experience;

        // TODO: 아이템 보상 등 추가 필요시 확장
    }
}
