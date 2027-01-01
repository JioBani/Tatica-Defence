using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Common.Data.Battlefields;
using Common.Data.Units.UnitLoadOuts;
using Common.Scripts.GlobalEventBus;
using Common.Scripts.ObjectPool;
using Common.Scripts.RepeatX;
using Common.Scripts.Rxs;
using Common.Scripts.StateBase;
using Common.Scripts.UniTaskHandles;
using Cysharp.Threading.Tasks;
using Scenes.Battle.Feature.Events;
using Tatica.Battle.Rounds.Domain.Contracts;
using Scenes.Battle.Feature.Units;
using Scenes.Battle.Feature.Units.ActionStates;
using Scenes.Battle.Feature.Units.UnitStats;
using UnityEngine;
using Random = UnityEngine.Random;

public enum RoundAggressorState
{
    Waiting,
    Spawning, // 스폰 중
    Spawned, // 스폰 완료
    Completed // 처치 완료
}

namespace Scenes.Battle.Feature.Rounds
{
    public class WaveSpawner : MonoBehaviour, IStateListener<RoundPhase>
    {
        [SerializeField] private UnitGenerator unitGenerator;
        [SerializeField] private List<Transform> spawnPoints;

        /// <summary>엑스트라 라운드 회차별 난이도 배수 산식 서비스.</summary>
        private readonly ExtraRoundDifficultyScaler _difficultyScaler = new();

        /// <summary>남은 침략자 수 카운트다운의 시작값(웨이브 총량)을 정비 프리뷰와 동일 출처로 계산하는 조립기.</summary>
        private readonly NextWaveCompositionAssembler _compositionAssembler = new();

        /// <summary>이번 라운드 웨이브 총량. 전투 진입 시 확정되며 남은 침략자 수 = 총량 − 처치 수의 기준이 된다.</summary>
        private int _waveTotal;

        /// <summary>이번 라운드 누적 처치 수. 처치 이벤트마다 1회 증가하며(풀 재사용 무관) 단조 감소 계약을 보장한다.</summary>
        private int _defeatedCount;

        /// <summary>처치 이벤트 구독 여부. 전투 진입/이탈에 대칭 구독·해제하며 중복을 막는다.</summary>
        private bool _defeatedSubscribed;

        // 한 라운드(Combat 페이즈) 동안의 스폰 작업을 제어할 취소 토큰 소스
        private CancellationTokenSource _roundContext;
        private readonly List<Units.Unit> _aggressors = new ();
        private readonly List<UniTaskHandle> _aggressorTaskHandles = new();

        public RoundAggressorState RoundAggressorState { get; private set; } = RoundAggressorState.Waiting;

        /// <summary>현재 라운드의 침략자 유닛 목록(QA 관측용 read-only). 라운드 종료 시 Clear 된다.</summary>
        public IReadOnlyList<Units.Unit> Aggressors => _aggressors;

        /// <summary>아직 살아있는(활성) 침략자 수(QA 관측용).</summary>
        public int RemainingAggressorCount => _aggressors.Count(aggressor => aggressor.gameObject.activeInHierarchy);

        /// <summary>
        /// UI가 구독하는 남은 침략자 수(잔여 처치 총량 = 웨이브 총량 − 누적 처치 수) 관측 표면.
        /// 활성 수(RemainingAggressorCount)와 달리 스폰 시차와 무관하게 단조 감소해 0(전멸)까지 카운트다운한다.
        /// </summary>
        public RxValue<int> RemainingWaveAggressorCount { get; } = new RxValue<int>(0);

        private void Awake()
        {
            // IStateListener 등록
            RoundCoordinator.Instance.RegisterListener(this);
        }

        // IStateListener 명시적 구현
        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Combat)
            {
                OnRoundEnter();
            }

            if (phaseType == RoundPhase.RoundLose)
            {
                DeSpawnAllAggressors();
            }
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType)
        {
            // Run 단계에서는 특별한 동작 없음
        }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Combat || phaseType == RoundPhase.RoundLose)
            {
                OnRoundEnd();
            }
        }

        private void OnDestroy()
        {
            // 씬 언로드(재도전 재로드 등) 시 RoundCoordinator가 먼저 파괴될 수 있어 존재를 확인한다.
            if (RoundCoordinator.Instance != null)
            {
                RoundCoordinator.Instance.UnregisterListener(this);
            }
            CancelGeneration();
            UnsubscribeDefeated();
        }

        private void Update()
        {
            // 스폰 중일 때 모든 태스크가 완료되었는지 확인
            if (RoundAggressorState == RoundAggressorState.Spawning && IsAllAggressorsSpawned())
            {
                RoundAggressorState = RoundAggressorState.Spawned;
            }

            // 스폰 완료 후 모든 침략자가 비활성화되었는지 확인
            if (
                RoundCoordinator.Instance.CurrentState == RoundPhase.Combat &&
                RoundAggressorState == RoundAggressorState.Spawned &&
                _aggressors.All(aggressor => !aggressor.gameObject.activeInHierarchy)
            )
            {
                RoundAggressorState = RoundAggressorState.Completed;
                
                GlobalEventBus.Publish<RoundAggressorCompletedEventDto>(new RoundAggressorCompletedEventDto());
            }
        }

        private void OnRoundEnter()
        {
            RoundAggressorState = RoundAggressorState.Spawning;

            // 남은 침략자 수 카운트다운의 시작값 = 이번 웨이브 총량(정비 프리뷰와 동일 출처). 처치 누적은 0에서 시작.
            RoundDefinition roundDefinition = RoundCoordinator.Instance.GetCurrentRoundDefinition();
            _waveTotal = _compositionAssembler.Assemble(roundDefinition).TotalCount;
            _defeatedCount = 0;
            RemainingWaveAggressorCount.Value = _waveTotal;
            SubscribeDefeated();

            // [탐지 가드] 웨이브 총량(프리뷰=원시 합산)이 실효 스폰 수(엔트리당 상한 반영)와 어긋나면
            // 카운트다운이 0(전멸)에 도달하지 못한다. 그 데이터가 들어오는 순간을 시끄럽게 드러낸다(값은 clamp 하지 않는다).
            // 근본 수정(웨이브 총량 출처가 실효 스폰 수를 반영)은 공용 출처(NextWaveCompositionAssembler)의 별건 의무다.
            int effectiveSpawnTotal = roundDefinition.spawnEntries.Sum(entry => Math.Min(entry.count, MaxSpawnCountPerEntry));
            if (_waveTotal != effectiveSpawnTotal)
            {
                Debug.LogError(
                    $"[WaveSpawner] 웨이브 총량({_waveTotal})이 실효 스폰 수({effectiveSpawnTotal})와 다르다 — " +
                    $"어떤 스폰 엔트리 수량이 상한({MaxSpawnCountPerEntry})을 초과한다. '남은 침략자 수'가 0에 도달하지 못하므로 " +
                    "웨이브 총량 출처(NextWaveCompositionAssembler)가 실효 스폰 수를 반영하도록 고쳐야 한다.");
            }

            GenerateAggressorByRound();
        }

        private void OnRoundEnd()
        {
            RoundAggressorState = RoundAggressorState.Waiting;

            _aggressors.Clear();
            CancelGeneration();
            UnsubscribeDefeated();

            // 남은 침략자 수 표시를 리셋한다(다음 라운드 진입 시 총량으로 다시 초기화된다).
            _waveTotal = 0;
            _defeatedCount = 0;
            RemainingWaveAggressorCount.Value = 0;
        }

        /// <summary>전투 진입 시 침략자 처치 이벤트 구독을 시작한다.</summary>
        private void SubscribeDefeated()
        {
            if (!_defeatedSubscribed)
            {
                GlobalEventBus.Subscribe<AggressorDefeatedEventDto>(OnAggressorDefeated);
                _defeatedSubscribed = true;
            }
        }

        /// <summary>전투 이탈·파괴 시 침략자 처치 이벤트 구독을 해제한다.</summary>
        private void UnsubscribeDefeated()
        {
            if (_defeatedSubscribed)
            {
                GlobalEventBus.Unsubscribe<AggressorDefeatedEventDto>(OnAggressorDefeated);
                _defeatedSubscribed = false;
            }
        }

        /// <summary>침략자 하나가 처치될 때 호출된다. 누적 처치를 1 늘리고 남은 침략자 수를 갱신한다.</summary>
        private void OnAggressorDefeated(AggressorDefeatedEventDto evt)
        {
            _defeatedCount++;
            RemainingWaveAggressorCount.Value = _waveTotal - _defeatedCount;
        }

        /// <summary>
        /// 라운드 실패 시 남은 침략자를 모두 DeSpawn 처리
        /// </summary>
        private void DeSpawnAllAggressors()
        {
            CancelGeneration();

            foreach (var aggressor in _aggressors)
            {
                if (aggressor.gameObject.activeInHierarchy)
                {
                    aggressor.GetComponent<Poolable>().DeSpawn();
                }
            }
        }
        
        /// <summary>
        /// 현재 라운드의 스폰 엔트리들을 순회하며 각각의 스폰 예약을 건다.
        /// fire-and-forget 형태로 예약만 걸고 즉시 반환한다.
        /// </summary>
        private void GenerateAggressorByRound()
        {
            _aggressorTaskHandles.Clear();
            // 이전 라운드의 토큰이 남아있을 수 있으므로 새 컨텍스트 생성
            _roundContext = new CancellationTokenSource();
            
            // 현재 라운드 정보 조회 (각 엔트리에는 지연시간, 수량, 유닛 로드아웃 포함)
            RoundDefinition roundDefinition = RoundCoordinator.Instance.GetCurrentRoundDefinition();

            // 각 스폰 엔트리별로 비동기 예약 실행 (완료를 기다리지 않음)
            foreach (var entry in roundDefinition.spawnEntries)
            {
                var handle = GenerateAggressors(entry).ToHandle(); // ← 한 번만 변환
                _aggressorTaskHandles.Add(handle);
            }
        }

        private const int MaxSpawnCountPerEntry = 4;

        /// <summary>
        /// 단일 스폰 엔트리를 처리한다.
        /// 1) 지정된 지연시간만큼 대기
        /// 2) 취소되었는지 확인
        /// 3) count 만큼 유닛 생성 (최대 4명까지)
        /// </summary>
        private async UniTask GenerateAggressors(SpawnEntry entry)
        {
            try
            {
                // 라운드 공용 취소 토큰 (Exit 등 트리거 시 취소됨)
                var token = _roundContext.Token;

                await UniTask.Delay(entry.spawnTime.ToTimeSpan(), cancellationToken: token);

                // 대기 중 취소되었으면 바로 종료
                if (token.IsCancellationRequested) return;

                // 최대 4명까지만 등장
                int spawnCount = Math.Min(entry.count, MaxSpawnCountPerEntry);

                // 스폰포인트를 셔플하여 겹치지 않게 분배
                var shuffledSpawnPoints = GetShuffledSpawnPointIndices(spawnCount);

                for (int i = 0; i < spawnCount; i++)
                {
                    GenerateAggressor(entry.aggressor, entry.star, shuffledSpawnPoints[i]);
                }
            }
            catch (OperationCanceledException)
            {
                // 취소는 정상 흐름이므로 별도 로그 없이 무시
            }
        }

        /// <summary>
        /// 스폰포인트 인덱스를 셔플하여 겹치지 않게 반환
        /// </summary>
        private List<int> GetShuffledSpawnPointIndices(int count)
        {
            var indices = Enumerable.Range(0, spawnPoints.Count).ToList();

            // Fisher-Yates 셔플
            for (int i = indices.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (indices[i], indices[j]) = (indices[j], indices[i]);
            }

            // 필요한 개수만큼 반환 (스폰포인트 수보다 많으면 전체 반환)
            return indices.Take(Math.Min(count, indices.Count)).ToList();
        }

        private void GenerateAggressor(UnitLoadoutAsset unitLoadout, int star, int spawnPointIndex)
        {
            Units.Unit unit = unitGenerator.GenerateAggressor(unitLoadout, star);

            // 엑스트라 라운드면 회차 서수 기반 난이도 배수를 침략자 능력치에 적용한다.
            ApplyExtraRoundDifficulty(unit);

            unit.transform.position = new Vector3(
                spawnPoints[spawnPointIndex].position.x,
                spawnPoints[spawnPointIndex].position.y,
                unit.transform.position.z
            );

            _aggressors.Add(unit);
        }

        /// <summary>엑스트라 라운드에서 스폰된 침략자에 회차별 난이도 배수를 적용한다. 정규 라운드면 아무것도 하지 않는다.</summary>
        private void ApplyExtraRoundDifficulty(Units.Unit unit)
        {
            int extraOrdinal = RoundCoordinator.Instance.CurrentExtraOrdinal;
            // 정규 라운드(-1)면 배수를 적용하지 않는다(정상 분기).
            if (extraOrdinal >= 0)
            {
                var extraConfig = RoundCoordinator.Instance.Battlefield.ExtraRounds;
                float difficultyPercent = _difficultyScaler.GetDifficultyPercent(extraConfig, extraOrdinal);

                // 핵심 위협 능력치(최대 체력·공격력)에 비율 수정자로 배수를 부여한다. 출처는 본 매니저.
                unit.StatSheet.MaxHealth.AddModifier(new StatModifier(this, StatModifierType.Percent, difficultyPercent));
                unit.StatSheet.Attack.AddModifier(new StatModifier(this, StatModifierType.Percent, difficultyPercent));

                // 최대 체력 배수 후, 생성 시 배수 이전 값으로 채워진 현재 체력을 늘어난 최대치에 맞춘다.
                unit.StatSheet.RecoverFullHealth();
            }
        }

        /// <summary>
        /// 라운드 종료 등 트리거 시 현재 진행 중인 모든 스폰 예약을 취소하고 자원 정리
        /// </summary>
        private void CancelGeneration()
        {
            _roundContext?.Cancel();   // 진행 중(대기 중) 작업들 일괄 취소 신호
            _roundContext?.Dispose();  // 토큰 소스 자원 해제
            _roundContext = null;
        }
        
        /// <summary>
        /// 모든 침략자가 소환 되었고, downed 인지 확인
        /// </summary>
        /// <returns></returns>
        public bool IsAllAggressorsCompleted()
        {
            return _aggressors.All(unit => unit.ActionStateController?.CurrentState == ActionStateType.Downed) &&
                   _aggressorTaskHandles.All(task => task.IsCompleted);
        }

        private bool IsAllAggressorsSpawned()
        {
            return _aggressorTaskHandles.All(task => task.IsCompleted);
        }
    }
}
