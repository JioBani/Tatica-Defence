// ─────────────────────────────────────────────
// SynergyCoordinator: 편성의 시너지를 준비해 SynergyBinder에 넘기고, 라운드 단계와 디버그 표시를 연결한다.
// 수와 티어 판정은 SynergySession이, 효과 적용은 SynergyController가 담당한다.
// Start()에서 SummonerRoster의 편성 데이터를 읽어 시너지 시스템을 자체 초기화한다.
// ─────────────────────────────────────────────
using System;
using System.Collections.Generic;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Events.RoundEvents;
using Scenes.Battle.Feature.Rounds;
using Scenes.Battle.Feature.SummonTrait;
using Scenes.Battle.Feature.Unit.SummonedUnits;
using Scenes.Battle.Feature.Unit.Summoners;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Synergies.Infrastructure;
using Tatica.Content.Summoners;
using Tatica.Content.Summoners.Infrastructure;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Scenes.Battle.Feature.Synergy
{
    public class SynergyCoordinator : SceneSingleton<SynergyCoordinator>, IStateListener<RoundPhase>
    {
        private readonly Dictionary<SynergyAsset, SynergyActivation> _synergyActivations = new();
        private readonly Dictionary<SynergyAsset, SynergyController> _controllers = new();

        private SynergyBinder _binder;
        private RoundCoordinator _rounds;

        /// <summary>소환수 → SummonerEffect 시너지 매핑. 편성 데이터에서 Start 시점에 결정적으로 구축.</summary>
        private readonly Dictionary<UnitLoadoutAsset, SynergyAsset> _unitSummonerEffectMap = new();

        /// <summary>
        /// SummonTrait 배정 결과 (소환수 → SummonTrait 매핑). 전장 시작 시 채워지고 종료 시 초기화된다.
        /// 인스펙터에서 런타임 상태 확인 가능, 외부에서는 GetSummonTrait 로 조회.
        /// </summary>
        /// <remarks>
        /// TODO: SummonTrait 관련 동작(분배·통합·조회·라이프사이클 정리)과 데이터의 응집도가 높아지면
        ///       (예: SummonTrait 전용 로직이 늘어나 SynergyCoordinator 의 본 책임과 분리되기 시작하면)
        ///       본 필드와 관련 메서드(DistributeAndIntegrateSummonTraits, GetSummonTrait,
        ///       OnBattleWin/Lose 핸들러의 SummonTrait 정리 부분, summonTraitMap 사용처)를
        ///       묶어 SummonTrait 전담 클래스로 분리한다. 분리 시 *데이터와 동작을 함께 묶어* 응집도를
        ///       유지한다 — 단순 데이터 홀더(Store)와 외부 서비스로 갈라놓는 패턴은 회피
        ///       (이전 SummonTraitStore + SummonTraitDistributor 분리 시 발생했던 스파게티 결합 회귀 방지).
        /// </remarks>
        [Header("SummonTrait 런타임 상태")]
        [SerializeField] private SerializableDictionary<UnitLoadoutAsset, SynergyAsset> summonTraitMap = new();

        /// <summary>시너지 → 보유 소환수 역참조 인덱스 (내부).</summary>
        private readonly Dictionary<SynergyAsset, List<UnitLoadoutAsset>> _synergyMembers = new();

        /// <summary>외부 노출용 readonly 뷰 — _synergyMembers 의 값 컬렉션을 IReadOnlyList 로 노출.</summary>
        private Dictionary<SynergyAsset, IReadOnlyList<UnitLoadoutAsset>> _synergyMembersPublic = new();

        /// <summary>모든 시너지 상태 목록. UI 표시 등 외부 조회용.</summary>
        public IReadOnlyDictionary<SynergyAsset, SynergyActivation> SynergyActivations => _synergyActivations;

        /// <summary>
        /// 시너지 → 보유 소환수 목록 역참조 통로. UI(시너지 상세 패널 등) 외부 조회용.
        /// 키 부재 시 사용자 측이 빈 목록으로 해석. 본 인덱스는 Start() 시점에 한 번 구축되며 이후 변경되지 않는다.
        /// 시너지 종류(소환술사 효과 / 소환수 특성) 무관 일반 책임 — 현재는 소환술사 효과 시너지에 한해 누적되며,
        /// 향후 소환수 특성 분배 도메인 로직이 추가되면 동일 인덱스에 자연 합산된다.
        /// </summary>
        public IReadOnlyDictionary<SynergyAsset, IReadOnlyList<UnitLoadoutAsset>> SynergyMembers => _synergyMembersPublic;

        /// <summary>SummonTrait 자산 목록 보관 SO. 인스펙터에서 연결.</summary>
        [Header("SummonTrait")]
        [SerializeField] private SummonTraitRegistry summonTraitRegistry;

        /// <summary>SummonTrait 균등 랜덤 분배 로직 서비스.</summary>
        private readonly SummonTraitDistributor _summonTraitDistributor = new();

        // TODO: 디버그용. 시너지 UI 구현 후 제거한다.
        [Header("디버그 (런타임 확인용)")]
        [SerializeField] private SerializableDictionary<string, string> debugSynergyStatus = new();

        protected override void OnAwakeSingleton() { }

        private void Start()
        {
            IReadOnlyList<SummonerLoadoutAsset> summoners = SummonerRoster.Instance.Summoners;

            // 시너지 시스템 일괄 초기화. SummonerEffect·SummonTrait 두 종류를 동일 흐름으로 처리한다.
            //
            // TODO: 전장 초기화 로직(편성 주입·씬 데이터 로드 등)이 본 호출보다 늦게 완료되어야 하는
            //       라이프사이클 의존성이 추가되면, RoundCoordinator 같은 전장 라이프사이클 주관 클래스에서
            //       적절한 시점에 이벤트(OnBattleStartEventDto 류)를 발행하고 본 초기화 호출을
            //       해당 이벤트 구독 핸들러로 이동하여 명시적 라이프사이클 결합으로 전환한다.
            InitializeAllSynergies(summoners);

            _rounds = RoundCoordinator.Instance;
            if (_rounds == null)
            {
                throw new InvalidOperationException("[SynergyCoordinator] RoundCoordinator가 없어 전투 동안 시너지를 유지할 수 없습니다.");
            }

            _binder = new SynergyBinder(_controllers.Values);
            _rounds.RegisterListener(this);
        }

        private void OnEnable()
        {
            GlobalEventBus.Subscribe<OnSummonedUnitChangedEventDto>(HandleSummonedUnitChanged);
            GlobalEventBus.Subscribe<OnBattleWinEventDto>(OnBattleWin);
            GlobalEventBus.Subscribe<OnBattleLoseEventDto>(OnBattleLose);
        }

        private void OnDisable()
        {
            GlobalEventBus.Unsubscribe<OnSummonedUnitChangedEventDto>(HandleSummonedUnitChanged);
            GlobalEventBus.Unsubscribe<OnBattleWinEventDto>(OnBattleWin);
            GlobalEventBus.Unsubscribe<OnBattleLoseEventDto>(OnBattleLose);

            // 씬을 내릴 때 RoundCoordinator가 먼저 파괴될 수 있다.
            if (_rounds != null)
            {
                _rounds.UnregisterListener(this);
            }
            _binder?.Dispose();
        }

        // IStateListener<RoundPhase> 명시적 구현
        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Combat)
            {
                _binder.BeginCombat();
            }
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType) { }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Combat)
            {
                _binder.EndCombat();
            }
        }

        /// <summary>전장 승리 시 SummonTrait 런타임 상태를 초기화한다.</summary>
        private void OnBattleWin(OnBattleWinEventDto _) => summonTraitMap.Clear();

        /// <summary>전장 패배 시 SummonTrait 런타임 상태를 초기화한다.</summary>
        private void OnBattleLose(OnBattleLoseEventDto _) => summonTraitMap.Clear();

        /// <summary>지정 소환수의 SummonTrait 배정 결과를 반환한다. 미배정 시 null.</summary>
        public SynergyAsset GetSummonTrait(UnitLoadoutAsset unit)
        {
            if (unit == null)
            {
                Debug.LogError("[SynergyCoordinator] GetSummonTrait: unit이 null입니다.");
                return null;
            }

            return summonTraitMap.TryGetValue(unit, out SynergyAsset trait) ? trait : null;
        }

        // ── 초기화 ──

        /// <summary>
        /// 시너지 시스템 일괄 초기화. SummonerEffect·SummonTrait 두 종류 시너지의 데이터 결정과 시스템 구축을
        /// 단일 메서드 내에서 순차 처리한다. 분리된 헬퍼 메서드를 두지 않는 이유는 멤버 변수를 통한
        /// 암묵적 의존성을 메서드 시그니처 밖으로 새지 않도록 하기 위함.
        ///
        /// 흐름:
        ///   Phase 1. 데이터 결정 — SummonerEffect 는 편성에서 결정적으로, SummonTrait 는 균등 랜덤 분배로
        ///            unit → synergy 매핑을 구축한다.
        ///   Phase 2. 시너지 → unit 역참조 인덱스 구축 — 두 종류 매핑을 합산한다.
        ///   Phase 3. 유니크 시너지마다 SynergyActivation 및 SynergyController 생성.
        ///   Phase 4. 외부 노출용 readonly 뷰 재구성.
        /// </summary>
        private void InitializeAllSynergies(IReadOnlyList<SummonerLoadoutAsset> summoners)
        {
            // ── Phase 1: 데이터 결정 ──

            // SummonerEffect: 편성에서 결정적으로 unit → effect 매핑 구축
            _unitSummonerEffectMap.Clear();
            var definitions = new List<SummonerDefinition>();
            var loadouts = new Dictionary<int, UnitLoadoutAsset>();
            foreach (SummonerLoadoutAsset summoner in summoners)
            {
                // 빠진 시너지와 소환수는 정의를 만들 때 에셋 이름과 함께 드러난다.
                definitions.Add(summoner.Summoner.CreateDefinition());
                foreach (UnitLoadoutAsset unit in summoner.Summoner.SummonPool)
                {
                    if (!loadouts.TryAdd(unit.Unit.ID, unit) && loadouts[unit.Unit.ID] != unit)
                    {
                        throw new InvalidOperationException(
                            $"[SynergyCoordinator] 소환수 '{loadouts[unit.Unit.ID].name}'과 '{unit.name}'이 같은 유닛 ID {unit.Unit.ID}을 씁니다.");
                    }
                    _unitSummonerEffectMap[unit] = summoner.Summoner.SummonerEffect;
                }
            }

            // SummonTrait: 균등 랜덤 분배로 unit → trait 매핑 구축
            summonTraitMap.Clear();
            if (summonTraitRegistry == null)
            {
                Debug.LogError("[SynergyCoordinator] summonTraitRegistry 미연결 — SummonTrait 분배 스킵");
            }
            else
            {
                // 이번에 뽑히지 않은 특성의 잘못된 설정도 시작할 때 드러낸다.
                foreach (SynergyAsset trait in summonTraitRegistry.Traits)
                {
                    SynergyControllerFactory.Instance.Validate(trait);
                }

                IReadOnlyList<SynergyAsset> traits = summonTraitRegistry.Traits;
                foreach ((int summonId, int traitIndex) in _summonTraitDistributor.Distribute(definitions, traits.Count))
                {
                    summonTraitMap[loadouts[summonId]] = traits[traitIndex];
                }
            }

            // ── Phase 2: 시너지 → unit 역참조 인덱스 구축 (두 종류 합산) ──
            _synergyMembers.Clear();
            foreach (KeyValuePair<UnitLoadoutAsset, SynergyAsset> kv in _unitSummonerEffectMap)
            {
                AddSynergyMember(kv.Value, kv.Key);
            }
            foreach (KeyValuePair<UnitLoadoutAsset, SynergyAsset> kv in summonTraitMap)
            {
                AddSynergyMember(kv.Value, kv.Key);
            }

            // ── Phase 3: 유니크 시너지마다 Activation + Controller 생성 ──
            foreach (SynergyAsset synergy in _synergyMembers.Keys)
            {
                if (_synergyActivations.ContainsKey(synergy))
                {
                    continue;
                }

                var activation = new SynergyActivation(synergy);
                _synergyActivations[synergy] = activation;
                _controllers[synergy] = SynergyControllerFactory.Instance.Create(activation);
                activation.ActiveTier.OnChange += _ => UpdateDebugStatus();
            }

            // ── Phase 4: 외부 노출 readonly 뷰 재구성 ──
            _synergyMembersPublic = new Dictionary<SynergyAsset, IReadOnlyList<UnitLoadoutAsset>>(_synergyMembers.Count);
            foreach (KeyValuePair<SynergyAsset, List<UnitLoadoutAsset>> kv in _synergyMembers)
            {
                _synergyMembersPublic[kv.Key] = kv.Value;
            }
        }

        /// <summary>시너지 → 보유 unit 역참조 인덱스에 한 항목을 추가한다. 동일 unit 중복은 자연 제거.</summary>
        private void AddSynergyMember(SynergyAsset synergy, UnitLoadoutAsset unit)
        {
            if (!_synergyMembers.TryGetValue(synergy, out List<UnitLoadoutAsset> list))
            {
                list = new List<UnitLoadoutAsset>();
                _synergyMembers[synergy] = list;
            }

            if (!list.Contains(unit))
            {
                list.Add(unit);
            }
        }

        // ── SummonedUnit Spawn 처리 ──

        /// <summary>SummonedUnit 스폰 시 역방향 맵에서 소환술사 효과와 SummonTrait를 조회하여 둘 다 주입한다.</summary>
        private void HandleSummonedUnitChanged(OnSummonedUnitChangedEventDto dto)
        {
            if (dto.Change == SummonedUnitChanges.Spawn)
            {
                UnitLoadoutAsset unit = dto.SummonedUnit.Loadout;
                var synergies = new List<SynergyAsset>();

                if (_unitSummonerEffectMap.TryGetValue(unit, out SynergyAsset summonerEffect))
                {
                    synergies.Add(summonerEffect);
                }

                if (summonTraitMap.TryGetValue(unit, out SynergyAsset summonTrait))
                {
                    synergies.Add(summonTrait);
                }

                dto.SummonedUnit.SetSynergies(synergies);
            }
        }

        /// <summary>디버그용: 인스펙터에 시너지 상태를 표시한다.</summary>
        private void UpdateDebugStatus()
        {
            debugSynergyStatus.Clear();

            foreach ((SynergyAsset definition, SynergyActivation activation) in _synergyActivations)
            {
                string tierText = activation.ActiveTier.Value.HasValue
                    ? $"Tier {activation.ActiveTier.Value.Value.Tier}"
                    : "비활성";
                debugSynergyStatus[definition.DisplayName] = $"{activation.Count}명 → {tierText}";
            }
        }
    }
}
