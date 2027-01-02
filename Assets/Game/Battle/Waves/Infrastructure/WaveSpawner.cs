using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Common.Scripts.UniTaskHandles;
using Cysharp.Threading.Tasks;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Battle.Waves.Application.Contracts;
using Tatica.Battle.Waves.Infrastructure.Contracts;
using Tatica.Content.Battlefields;
using Tatica.Content.Units;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Tatica.Battle.Waves.Infrastructure
{
    public class WaveSpawner : MonoBehaviour, IStateListener<RoundPhase>
    {
        [SerializeField] private UnitGenerator unitGenerator;
        [SerializeField] private List<Transform> spawnPoints;

        /// <summary>엑스트라 라운드 회차별 난이도 배수 산식 서비스.</summary>
        private readonly ExtraRoundDifficultyScaler _difficultyScaler = new();

        /// <summary>난이도 배수로 준 수정자의 출처.</summary>
        private readonly StatModifierSource _difficultySource = new();

        /// <summary>남은 침략자 수 카운트다운의 시작값(웨이브 총량)을 정비 프리뷰와 동일 출처로 계산하는 조립기.</summary>
        private readonly WavePlanAssembler _planAssembler = new();

        /// <summary>이번 라운드 웨이브 총량. 전투 진입 시 확정되며 남은 침략자 수 = 총량 − 처치 수의 기준이 된다.</summary>
        private int _waveTotal;

        /// <summary>이번 라운드 누적 처치 수. 처치 이벤트마다 1회 증가하며(풀 재사용 무관) 단조 감소 계약을 보장한다.</summary>
        private int _defeatedCount;

        /// <summary>처치 이벤트 구독 여부. 전투 진입/이탈에 대칭 구독·해제하며 중복을 막는다.</summary>
        private bool _defeatedSubscribed;

        // 한 라운드(Combat 페이즈) 동안의 스폰 작업을 제어할 취소 토큰 소스
        private CancellationTokenSource _roundContext;
        private readonly List<Unit> _invaders = new ();
        private readonly List<UniTaskHandle> _invaderTaskHandles = new();

        public WaveState WaveState { get; private set; } = WaveState.Waiting;

        /// <summary>현재 라운드의 침략자 유닛 목록(QA 관측용 read-only). 라운드 종료 시 Clear 된다.</summary>
        public IReadOnlyList<Unit> Invaders => _invaders;

        /// <summary>아직 살아있는(활성) 침략자 수(QA 관측용).</summary>
        public int RemainingInvaderCount => _invaders.Count(invader => invader.gameObject.activeInHierarchy);

        /// <summary>
        /// UI가 구독하는 남은 침략자 수(잔여 처치 총량 = 웨이브 총량 − 누적 처치 수) 관측 표면.
        /// 활성 수(RemainingInvaderCount)와 달리 스폰 시차와 무관하게 단조 감소해 0(전멸)까지 카운트다운한다.
        /// </summary>
        public RxValue<int> RemainingWaveInvaderCount { get; } = new RxValue<int>(0);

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
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType)
        {
            // Run 단계에서는 특별한 동작 없음
        }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Combat)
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
            if (WaveState == WaveState.Spawning && IsAllInvadersSpawned())
            {
                WaveState = WaveState.Spawned;
            }

            // 스폰 완료 후 모든 침략자가 비활성화되었는지 확인
            if (
                RoundCoordinator.Instance.CurrentState == RoundPhase.Combat &&
                WaveState == WaveState.Spawned &&
                _invaders.All(invader => !invader.gameObject.activeInHierarchy)
            )
            {
                WaveState = WaveState.Completed;
                
                GlobalEventBus.Publish<WaveCleared>(new WaveCleared());
            }
        }

        private void OnRoundEnter()
        {
            WaveState = WaveState.Spawning;

            // 남은 침략자 수 카운트다운의 시작값 = 이번 웨이브 총량(정비 프리뷰와 동일 출처). 처치 누적은 0에서 시작.
            RoundDefinition roundDefinition = RoundCoordinator.Instance.GetCurrentRoundDefinition();
            _waveTotal = _planAssembler.Assemble(roundDefinition).TotalCount;
            _defeatedCount = 0;
            RemainingWaveInvaderCount.Value = _waveTotal;
            SubscribeDefeated();

            GenerateInvaderByRound();
        }

        /// <summary>전투를 벗어날 때 이번 시도의 스폰 예약과 남은 침략자를 정리한다. 승리, 패배와 퇴장이 모두 이 경로를 지난다.</summary>
        private void OnRoundEnd()
        {
            WaveState = WaveState.Waiting;

            CancelGeneration();
            UnsubscribeDefeated();
            DeSpawnActiveInvaders();
            _invaders.Clear();

            // 남은 침략자 수 표시를 리셋한다(다음 라운드 진입 시 총량으로 다시 초기화된다).
            _waveTotal = 0;
            _defeatedCount = 0;
            RemainingWaveInvaderCount.Value = 0;
        }

        /// <summary>전투 진입 시 침략자 처치 이벤트 구독을 시작한다.</summary>
        private void SubscribeDefeated()
        {
            if (!_defeatedSubscribed)
            {
                GlobalEventBus.Subscribe<InvaderDefeated>(HandleInvaderDefeated);
                _defeatedSubscribed = true;
            }
        }

        /// <summary>전투 이탈·파괴 시 침략자 처치 이벤트 구독을 해제한다.</summary>
        private void UnsubscribeDefeated()
        {
            if (_defeatedSubscribed)
            {
                GlobalEventBus.Unsubscribe<InvaderDefeated>(HandleInvaderDefeated);
                _defeatedSubscribed = false;
            }
        }

        /// <summary>침략자 하나가 처치될 때 호출된다. 누적 처치를 1 늘리고 남은 침략자 수를 갱신한다.</summary>
        private void HandleInvaderDefeated(InvaderDefeated evt)
        {
            _defeatedCount++;
            RemainingWaveInvaderCount.Value = _waveTotal - _defeatedCount;
        }

        private void DeSpawnActiveInvaders()
        {
            foreach (var invader in _invaders)
            {
                if (invader.gameObject.activeInHierarchy)
                {
                    invader.GetComponent<Poolable>().DeSpawn();
                }
            }
        }
        
        /// <summary>
        /// 현재 라운드의 스폰 엔트리들을 순회하며 각각의 스폰 예약을 건다.
        /// fire-and-forget 형태로 예약만 걸고 즉시 반환한다.
        /// </summary>
        private void GenerateInvaderByRound()
        {
            _invaderTaskHandles.Clear();
            // 이전 라운드의 토큰이 남아있을 수 있으므로 새 컨텍스트 생성
            _roundContext = new CancellationTokenSource();
            
            // 현재 라운드 정보 조회 (각 엔트리에는 지연시간, 수량, 유닛 로드아웃 포함)
            RoundDefinition roundDefinition = RoundCoordinator.Instance.GetCurrentRoundDefinition();

            // 각 스폰 엔트리별로 비동기 예약 실행 (완료를 기다리지 않음)
            foreach (SpawnDefinition spawn in roundDefinition.Spawns)
            {
                var handle = GenerateInvaders(spawn).ToHandle(); // ← 한 번만 변환
                _invaderTaskHandles.Add(handle);
            }
        }

        /// <summary>
        /// 단일 스폰 엔트리를 처리한다.
        /// 1) 지정된 지연시간만큼 대기
        /// 2) 취소되었는지 확인
        /// 3) Count 만큼 유닛 생성
        /// </summary>
        private async UniTask GenerateInvaders(SpawnDefinition spawn)
        {
            try
            {
                // 라운드 공용 취소 토큰 (Exit 등 트리거 시 취소됨)
                var token = _roundContext.Token;

                await UniTask.Delay(spawn.Delay, cancellationToken: token);

                // 대기 중 취소되었으면 바로 종료
                if (token.IsCancellationRequested) return;

                // 스폰포인트를 셔플하여 겹치지 않게 분배
                var shuffledSpawnPoints = GetShuffledSpawnPointIndices(spawn.Count);
                UnitLoadoutAsset loadout = RoundCoordinator.Instance.GetInvaderLoadout(spawn.Invader.Id);

                for (int i = 0; i < spawn.Count; i++)
                {
                    GenerateInvader(loadout, spawn.Star, shuffledSpawnPoints[i]);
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

        private void GenerateInvader(UnitLoadoutAsset unitLoadout, int star, int spawnPointIndex)
        {
            Unit unit = unitGenerator.GenerateInvader(unitLoadout, star);

            // 엑스트라 라운드면 회차 서수 기반 난이도 배수를 침략자 능력치에 적용한다.
            ApplyExtraRoundDifficulty(unit);

            unit.transform.position = new Vector3(
                spawnPoints[spawnPointIndex].position.x,
                spawnPoints[spawnPointIndex].position.y,
                unit.transform.position.z
            );

            _invaders.Add(unit);
        }

        /// <summary>엑스트라 라운드에서 스폰된 침략자에 회차별 난이도 배수를 적용한다. 정규 라운드면 아무것도 하지 않는다.</summary>
        private void ApplyExtraRoundDifficulty(Unit unit)
        {
            int extraOrdinal = RoundCoordinator.Instance.CurrentExtraOrdinal;
            // 정규 라운드(-1)면 배수를 적용하지 않는다(정상 분기).
            if (extraOrdinal >= 0)
            {
                ExtraRoundDefinition extraRounds = RoundCoordinator.Instance.Battlefield.ExtraRounds;
                float difficultyPercent = _difficultyScaler.GetDifficultyPercent(extraRounds, extraOrdinal);

                // 핵심 위협 능력치(최대 체력·공격력)에 비율 수정자로 배수를 부여한다.
                unit.StatSheet.SetModifier(UnitStatKind.MaxHealth, _difficultySource, StatModifierType.Percent, difficultyPercent);
                unit.StatSheet.SetModifier(UnitStatKind.Attack, _difficultySource, StatModifierType.Percent, difficultyPercent);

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

        private bool IsAllInvadersSpawned()
        {
            return _invaderTaskHandles.All(task => task.IsCompleted);
        }
    }
}
