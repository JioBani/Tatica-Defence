using System;
using System.Threading;
using Common.Data.Battlefields;
using Common.Scripts.GlobalEventBus;
using Common.Scripts.Rxs;
using Common.Scripts.SceneDataManager;
using Common.Scripts.StateBase;
using Cysharp.Threading.Tasks;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Events.RoundEvents;
using Scenes.Battle.Feature.Rounds.Phases;
using Scenes.Battle.Feature.Unit.Defenders;
using UnityEngine;

namespace Scenes.Battle.Feature.Rounds
{

    public class RoundManager : StateBaseController<PhaseType>, IStateListener<PhaseType>
    {
        static RoundManager _instance;
        static bool _quitting;
        public int RoundIndex { get; private set; } = 0;
        [SerializeField] private RoundAggressorManager roundAggressorManager;
        [SerializeField] private DefenderManager defenderManager;

        [Header("Phase Transition Times")]
        [SerializeField] private float readyPhaseDuration = 3f;
        [SerializeField] private float endPhaseDuration = 3f;

        public const int MaxFailCount = 3;

        public RxValue<int> RoundFailCount { get; private set; } = new RxValue<int>(0);

        /// <summary>엑스트라 구간에 진입했는지 여부. 엑스트라 전용 UI('클리어 확정 후 퇴장' 버튼 등)의 노출 제어에 구독된다.</summary>
        public RxValue<bool> IsExtraRoundActive { get; private set; } = new RxValue<bool>(false);

        /// <summary>이번 전장에서 앞으로 더 허용되는 패배 횟수를 반환한다. 남은 패배 표기 UI가 이 값을 그대로 표기한다.</summary>
        public int RemainingFailCount
        {
            get
            {
                // 엑스트라 구간은 잔여 패배를 0으로 취급한다(정규 구간에서 누적된 패배 횟수와 무관하게 0).
                if (CurrentExtraOrdinal >= 0)
                {
                    return 0;
                }
                else
                {
                    return MaxFailCount - RoundFailCount.Value;
                }
            }
        }

        public bool IsMissionFailed => RoundFailCount.Value >= MaxFailCount;

        private CancellationTokenSource _endPhaseCts;
        private CancellationTokenSource _readyPhaseCts;
        private CancellationTokenSource _roundLoseCts;

        private bool _isRetry;

        public static RoundManager Instance
        {
            get
            {
                if (_quitting) return null;

                // 이미 캐시되어 있으면 반환
                if (_instance != null) return _instance;

                _instance = FindFirstObjectByType<RoundManager>(FindObjectsInactive.Exclude);

                return _instance;
            }
        }

        /// <summary>
        /// 현재 전장 데이터 (SceneDataManager에서 가져옴)
        /// </summary>
        public BattlefieldData Battlefield => SceneDataManager.Instance.selectedBattlefield.Get();

        protected override void Awake()
        {
            base.Awake();

            DebugMode = true;

            // IStateListener 등록 (자기 자신)
            RegisterListener(this);
        }

        private void Start()
        {
            StartRound();
        }

        private void OnEnable()
        {
            RoundFailCount.Value = 0;
            IsExtraRoundActive.Value = false;

            // 침략자 모두 처치 이벤트 구독
            GlobalEventBus.Subscribe<RoundAggressorCompletedEventDto>(OnAggressorAllCompleted);

            // 라운드 실패 이벤트 구독
            GlobalEventBus.Subscribe<OnRoundLoseEventDto>(OnRoundLose);
        }

        private void OnDisable()
        {
            GlobalEventBus.Unsubscribe<RoundAggressorCompletedEventDto>(OnAggressorAllCompleted);
            GlobalEventBus.Unsubscribe<OnRoundLoseEventDto>(OnRoundLose);
            _endPhaseCts?.Cancel();
            _endPhaseCts?.Dispose();
            _readyPhaseCts?.Cancel();
            _readyPhaseCts?.Dispose();
            _roundLoseCts?.Cancel();
            _roundLoseCts?.Dispose();
        }

        // IStateListener 명시적 구현
        void IStateListener<PhaseType>.OnStateEnter(PhaseType phaseType)
        {
            switch (phaseType)
            {
                case PhaseType.Maintenance:
                    // 회차 증가(재도전 스킵)는 리스너 통지 전 AdvanceRoundIndexForMaintenance()에서 처리한다.
                    // 증분을 이 리스너 콜백에서 하면 다른 정비 리스너(다음 웨이브 프리뷰·라운드 수입)와 통지 순서가 경쟁해
                    // 프리뷰가 증분 전 회차를 읽는 오프바이원이 발생하기 때문이다.
                    break;

                case PhaseType.Ready:
                    WaitAndTransitionToCombat().Forget();
                    break;

                case PhaseType.End:
                    WaitAndTransitionToMaintenance().Forget();
                    break;

                case PhaseType.RoundLose:
                    RoundFailCount.Value++;
                    _isRetry = true;
                    WaitAndTransitionAfterRoundLose().Forget();
                    break;

                case PhaseType.BattleWin:
                    // 전장이 종료되면 엑스트라 진행 관측을 내려 엑스트라 전용 UI(퇴장 버튼 등)를 닫고, 종료 후 승리 재요청을 차단한다.
                    IsExtraRoundActive.Value = false;
                    GlobalEventBus.Publish(new OnBattleWinEventDto());
                    break;

                case PhaseType.BattleLose:
                    IsExtraRoundActive.Value = false;
                    GlobalEventBus.Publish(new OnBattleLoseEventDto());
                    break;
            }
        }

        void IStateListener<PhaseType>.OnStateRun(PhaseType phaseType)
        {
            // Run 단계에서는 특별한 동작 없음
        }

        void IStateListener<PhaseType>.OnStateExit(PhaseType phaseType)
        {
            // Exit 단계에서는 특별한 동작 없음
        }

        protected override PhaseType CheckStateTransition(PhaseType currentPhase)
        {
            // 각 Phase별 전환 조건 체크
            switch (currentPhase)
            {
                case PhaseType.Maintenance:
                    // Maintenance는 SetReady() 호출로만 전환
                    break;

                case PhaseType.Ready:
                    // Ready -> Combat: 3초 후 자동 전환 (UniTask로 처리)
                    break;

                case PhaseType.Combat:
                    break;

                case PhaseType.RoundLose:
                    // RoundLose는 UniTask로 자동 전환
                    break;

                case PhaseType.BattleLose:
                    // BattleLose는 전환 없음
                    break;

                case PhaseType.End:
                    // End는 3초 후 자동 전환 (UniTask로 처리)
                    break;
            }

            return currentPhase;
        }

        public void StartRound()
        {
            // 임무 완수(승리 확정) 판정은 정규 라운드가 최소 1개 있어야 정의된다. 0개 전장은 지원 대상이 아니므로 조용히 두지 않고 즉시 드러낸다.
            if (Battlefield.Rounds.Count < 1)
            {
                throw new InvalidOperationException(
                    $"[RoundManager] 전장 '{Battlefield.BattlefieldName}' 에 정규 라운드가 없다(정규 라운드는 최소 1개 필요).");
            }

            // 첫 정비 진입도 다른 정비 진입과 동일하게 회차를 먼저 확정한 뒤 리스너에 통지한다.
            AdvanceRoundIndexForMaintenance();
            StartStateBase(PhaseType.Maintenance);
        }

        /// <summary>정규 라운드를 모두 클리어해 임무가 완수되었을 때, 확정된 클리어 보상 스냅샷을 실어 임무 완수 신호를 발행한다.</summary>
        private void PublishMissionCompleted()
        {
            RewardData reward = Battlefield.Reward;

            // 보상 결손이면 "보상 확정" 계약이 성립하지 않으므로, 널을 확정값으로 성공처럼 전파하지 않고 즉시 드러낸다.
            if (reward == null)
            {
                throw new InvalidOperationException(
                    $"[RoundManager] 전장 '{Battlefield.BattlefieldName}' 의 클리어 보상이 설정되지 않았다(임무 완수 보상 확정 불가).");
            }

            // 발행 순간의 보상 값을 복사한 불변 스냅샷으로 싣는다(원본 변경에도 확정값 불변).
            GlobalEventBus.Publish(new OnMissionCompletedEventDto(reward.mana, reward.experience));
        }

        /// <summary>현재 회차 인덱스에 해당하는 라운드 구성을 반환한다. 정규 범위 밖이면 엑스트라 기본 구성을 반환한다.</summary>
        public RoundData GetCurrentRoundData()
        {
            var rounds = Battlefield.Rounds;
            int normalRoundCount = rounds.Count;

            if (RoundIndex < normalRoundCount)
            {
                // 정규 라운드 구간.
                return rounds[RoundIndex];
            }
            else
            {
                // 정규 범위를 벗어남 = 엑스트라 구간.
                ExtraRoundConfig extra = Battlefield.ExtraRounds;

                // 엑스트라 비활성인데 여기 도달하면 종료 분기가 어긋난 진행 불변식 위반이다 — fallback 없이 즉시 중단한다.
                if (extra == null || !extra.enabled)
                {
                    throw new InvalidOperationException(
                        $"[RoundManager] 엑스트라 비활성 전장에서 정규 범위를 벗어난 라운드 조회(RoundIndex={RoundIndex}, 정규 수={normalRoundCount}). 종료 분기 불변식이 깨졌다.");
                }

                // 엑스트라 활성인데 기본 구성이 비어 있으면 진행 불가한 데이터 셋업 오류다 — 빈 라운드로 진행하지 않고 즉시 중단한다.
                if (extra.baseRound == null || extra.baseRound.spawnEntries == null || extra.baseRound.spawnEntries.Count == 0)
                {
                    throw new InvalidOperationException(
                        $"[RoundManager] 엑스트라 활성 전장 '{Battlefield.BattlefieldName}' 의 엑스트라 기본 라운드 구성이 비어 있다. 전장 데이터를 확인하라.");
                }

                return extra.baseRound;
            }
        }

        /// <summary>현재 라운드가 엑스트라면 0-기반 서수를, 정규면 -1 을 반환한다.</summary>
        public int CurrentExtraOrdinal
        {
            get
            {
                int normalRoundCount = Battlefield.Rounds.Count;
                return RoundIndex >= normalRoundCount ? RoundIndex - normalRoundCount : -1;
            }
        }

        public void SetReady()
        {
            if (CurrentState == PhaseType.Maintenance)
            {
                RequestStateChange(PhaseType.Ready);
            }
        }

        /// <summary>엑스트라 라운드 진행 중 플레이어가 '클리어 확정 후 퇴장'을 확정했을 때 호출된다. 승리(클리어 확정)로 전장을 종료한다.</summary>
        public void ConfirmExtraClearAndExit()
        {
            // 엑스트라 구간이며 아직 전장이 종료되지 않은 경우에만 승리 클리어 확정 종료를 1회 수락한다.
            // 첫 확인으로 이미 종료(BattleWin/BattleLose)에 든 뒤의 재호출은 승리 이벤트 중복을 부르므로 배선 이상으로 보고 거부한다.
            bool inExtra = CurrentExtraOrdinal >= 0;
            bool alreadyEnded = CurrentState == PhaseType.BattleWin || CurrentState == PhaseType.BattleLose;
            if (inExtra && !alreadyEnded)
            {
                RequestStateChange(PhaseType.BattleWin);
            }
            else
            {
                Debug.LogError(
                    $"[RoundManager] '클리어 확정 후 퇴장'이 부적합 상태에서 호출되었다(엑스트라={inExtra}, 이미종료={alreadyEnded}, RoundIndex={RoundIndex}). 승리 종료로 전이하지 않는다.");
            }
        }

        /// <summary>정비 페이즈로 진입시키기 직전에 회차 증가(재도전이면 스킵)를 확정한다.</summary>
        private void AdvanceRoundIndexForMaintenance()
        {
            // 리스너 통지 전에 증분을 끝내야 정비 리스너(다음 웨이브 프리뷰·라운드 수입)가 항상 증분 후(=곧 싸울) 회차를 관측한다.
            // 재도전이면 같은 라운드를 재플레이하므로 회차를 올리지 않는다.
            if (_isRetry)
            {
                _isRetry = false;
            }
            else
            {
                IncrementRoundIndex();
            }
        }

        public void IncrementRoundIndex()
        {
            RoundIndex++;

            // 회차가 엑스트라 구간에 진입하면 엑스트라 전용 UI 노출을 위해 관측값을 갱신한다(RxValue라 실제 변화 시에만 통지된다).
            IsExtraRoundActive.Value = CurrentExtraOrdinal >= 0;
        }

        // 라운드의 모든 침략자가 처치되었을 때
        private void OnAggressorAllCompleted(RoundAggressorCompletedEventDto _)
        {
            // 전투 페이즈면 종료 페이즈로 전환
            if (CurrentState == PhaseType.Combat)
            {
                RequestStateChange(PhaseType.End);
            }
        }

        // 침략자가 왼쪽 끝에 도달하여 라운드 실패
        private void OnRoundLose(OnRoundLoseEventDto _)
        {
            if (CurrentState == PhaseType.Combat)
            {
                // 엑스트라 구간의 패배는 잔여 패배 0 규칙에 따라 라운드 실패(재도전) 경로를 건너뛰고,
                // 임무는 이미 완수된 상태이므로 실패가 아니라 전장 종료(승리 정산) 흐름으로 즉시 전이한다.
                if (CurrentExtraOrdinal >= 0)
                {
                    RequestStateChange(PhaseType.BattleWin);
                }
                else
                {
                    RequestStateChange(PhaseType.RoundLose);
                }
            }
        }

        /// <summary>
        /// Ready 페이즈 진입 시 3초 대기 후 Combat 페이즈로 전환
        /// </summary>
        private async UniTaskVoid WaitAndTransitionToCombat()
        {
            // 기존 취소 토큰 정리
            _readyPhaseCts?.Cancel();
            _readyPhaseCts?.Dispose();
            _readyPhaseCts = new CancellationTokenSource();

            try
            {
                // 설정된 시간만큼 대기
                await UniTask.Delay(TimeSpan.FromSeconds(readyPhaseDuration), cancellationToken: _readyPhaseCts.Token);

                // Combat 페이즈로 전환
                if (CurrentState == PhaseType.Ready)
                {
                    RequestStateChange(PhaseType.Combat);
                }
            }
            catch (OperationCanceledException)
            {
                // 취소된 경우 아무 작업도 하지 않음
            }
        }

        /// <summary>End 페이즈 진입 시 대기 후 다음 페이즈(종료 또는 다음 라운드)로 전환한다.</summary>
        private async UniTaskVoid WaitAndTransitionToMaintenance()
        {
            // 기존 취소 토큰 정리
            _endPhaseCts?.Cancel();
            _endPhaseCts?.Dispose();
            _endPhaseCts = new CancellationTokenSource();

            try
            {
                // 설정된 시간만큼 대기
                await UniTask.Delay(TimeSpan.FromSeconds(endPhaseDuration), cancellationToken: _endPhaseCts.Token);

                if (CurrentState == PhaseType.End)
                {
                    int normalRoundCount = Battlefield.Rounds.Count;
                    bool isLastNormalRound = RoundIndex >= normalRoundCount - 1;
                    ExtraRoundConfig extra = Battlefield.ExtraRounds;
                    bool extraEnabled = extra != null && extra.enabled;

                    // 정규 마지막 라운드를 막 클리어한 순간(엑스트라 여부 무관) 임무 완수(승리 확정)로 판정하고 확정 보상을 실어 신호한다.
                    // 엑스트라 연장 중(회차가 정규 범위를 넘어선 이후)에는 이 조건이 성립하지 않아 재발행되지 않는다.
                    if (RoundIndex == normalRoundCount - 1)
                    {
                        PublishMissionCompleted();
                    }

                    // 마지막 정규 라운드를 클리어했고 엑스트라가 비활성이면 전장을 종료(BattleWin), 그 외(정규가 더 남았거나 엑스트라 활성)면 다음 라운드로 연장한다.
                    // 엑스트라 활성 전장은 이 상태 전이(정비 재진입)가 곧 엑스트라 진행 시작 신호가 되어 끝없이 연장된다.
                    bool shouldTerminate = isLastNormalRound && !extraEnabled;
                    if (shouldTerminate)
                    {
                        RequestStateChange(PhaseType.BattleWin);
                    }
                    else
                    {
                        // 정비 재진입 전에 회차를 먼저 올려 프리뷰·수입이 다음 라운드 기준으로 정합되게 한다.
                        AdvanceRoundIndexForMaintenance();
                        RequestStateChange(PhaseType.Maintenance);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // 취소된 경우 아무 작업도 하지 않음
            }
        }

        /// <summary>
        /// RoundLose 페이즈 진입 시 대기 후 다음 페이즈로 전환
        /// 임무 실패(3회)면 BattleLose, 아니면 Maintenance(재도전)
        /// </summary>
        private async UniTaskVoid WaitAndTransitionAfterRoundLose()
        {
            _roundLoseCts?.Cancel();
            _roundLoseCts?.Dispose();
            _roundLoseCts = new CancellationTokenSource();

            try
            {
                await UniTask.Delay(TimeSpan.FromSeconds(endPhaseDuration), cancellationToken: _roundLoseCts.Token);

                if (CurrentState == PhaseType.RoundLose)
                {
                    if (IsMissionFailed)
                    {
                        RequestStateChange(PhaseType.BattleLose);
                    }
                    else
                    {
                        // 재도전 정비 진입 — AdvanceRoundIndexForMaintenance가 _isRetry면 증분을 스킵해 같은 라운드를 재플레이한다.
                        AdvanceRoundIndexForMaintenance();
                        RequestStateChange(PhaseType.Maintenance);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // 취소된 경우 아무 작업도 하지 않음
            }
        }
    }
}
