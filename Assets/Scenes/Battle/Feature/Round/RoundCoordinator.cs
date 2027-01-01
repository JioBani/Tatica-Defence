using System;
using System.Threading;
using Common.Data.Battlefields;
using Common.Scripts.GlobalEventBus;
using Common.Scripts.SceneTransfer;
using Common.Scripts.StateBase;
using Cysharp.Threading.Tasks;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Events.RoundEvents;
using Scenes.Battle.Feature.Unit.Defenders;
using Tatica.Battle.Rounds.Application;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using UnityEngine;

namespace Scenes.Battle.Feature.Rounds
{
    /// <summary>
    /// 라운드 진행 규칙을 씬에 연결한다. 전장 에셋, 대기 시간, 전역 이벤트와 현재 페이즈를 맡는다.
    /// 회차·재도전·패배 판정은 IRoundDriver에 요청한다.
    /// </summary>
    public class RoundCoordinator : StateBaseController<RoundPhase>, IStateListener<RoundPhase>, IRoundHost
    {
        static RoundCoordinator _instance;
        static bool _quitting;

        [SerializeField] private WaveSpawner waveSpawner;
        [SerializeField] private SummonedUnitRoster summonedUnitRoster;

        [Header("Phase Transition Times")]
        [SerializeField] private float readyPhaseDuration = 3f;
        [SerializeField] private float endPhaseDuration = 3f;

        public const int MaxFailCount = RoundFlow.MaxFailureCount;

        private IRoundDriver _flow;

        // 다른 컴포넌트의 Awake·OnEnable이 먼저 실행되어도 조회와 구독이 가능하도록 처음 쓸 때 만든다.
        private IRoundDriver Flow => _flow ??= new RoundFlow(this);

        public int RoundIndex => Flow.RoundIndex;

        public IRoundValue<int> RoundFailCount => Flow.FailureCount;

        /// <summary>엑스트라 구간에 진입했는지 여부. 엑스트라 전용 UI('클리어 확정 후 퇴장' 버튼 등)의 노출 제어에 구독된다.</summary>
        public IRoundValue<bool> IsExtraRoundActive => Flow.IsExtraActive;

        /// <summary>이번 전장에서 앞으로 더 허용되는 패배 횟수를 반환한다. 엑스트라 구간에서는 0이다.</summary>
        public int RemainingFailCount => Flow.RemainingFailureCount;

        /// <summary>현재 라운드가 엑스트라면 0-기반 서수를, 정규면 -1 을 반환한다.</summary>
        public int CurrentExtraOrdinal => Flow.ExtraOrdinal;

        private IDisposable _aggressorCompletedSubscription;
        private IDisposable _roundLoseSubscription;

        /// <summary>진행 중인 페이즈 대기. 페이즈는 한 번에 하나이므로 새 대기가 이전 대기를 대신한다.</summary>
        private CancellationTokenSource _phaseDelay;

        public static RoundCoordinator Instance
        {
            get
            {
                if (_quitting) return null;

                // 이미 캐시되어 있으면 반환
                if (_instance != null) return _instance;

                _instance = FindFirstObjectByType<RoundCoordinator>(FindObjectsInactive.Exclude);

                return _instance;
            }
        }

        /// <summary>
        /// 현재 전장 데이터 (SceneTransferStore에서 가져옴)
        /// </summary>
        public BattlefieldAsset Battlefield => SceneTransferStore.Instance.selectedBattlefield.Get();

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
            Flow.ResetRecords();

            // 침략자 모두 처치 이벤트 구독
            _aggressorCompletedSubscription =
                GlobalEventBus.Subscribe<RoundAggressorCompletedEventDto>(OnAggressorAllCompleted);

            // 라운드 실패 이벤트 구독
            _roundLoseSubscription = GlobalEventBus.Subscribe<OnRoundLoseEventDto>(OnRoundLose);
        }

        private void OnDisable()
        {
            _aggressorCompletedSubscription?.Dispose();
            _aggressorCompletedSubscription = null;
            _roundLoseSubscription?.Dispose();
            _roundLoseSubscription = null;
            CancelPhaseDelay();
        }

        // IStateListener 명시적 구현
        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phase)
        {
            // 패배 기록과 종료 통지는 이 콜백의 순서에 맞춰 처리한다. 먼저 등록된 리스너는 기록 전의 값을 읽는다.
            Flow.HandlePhaseEntered(phase);

            switch (phase)
            {
                case RoundPhase.Ready:
                    CompletePhaseAfterDelayAsync(readyPhaseDuration, Flow.CompleteReady).Forget();
                    break;

                case RoundPhase.End:
                    CompletePhaseAfterDelayAsync(endPhaseDuration, Flow.CompleteVictory).Forget();
                    break;

                case RoundPhase.RoundLose:
                    CompletePhaseAfterDelayAsync(endPhaseDuration, Flow.CompleteDefeat).Forget();
                    break;
            }
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phase)
        {
            // Run 단계에서는 특별한 동작 없음
        }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phase)
        {
            // Exit 단계에서는 특별한 동작 없음
        }

        // IRoundHost 명시적 구현
        int IRoundHost.NormalRoundCount => Battlefield.Rounds.Count;

        bool IRoundHost.IsExtraEnabled
        {
            get
            {
                ExtraRoundConfig extra = Battlefield.ExtraRounds;
                return extra != null && extra.enabled;
            }
        }

        RoundPhase IRoundHost.CurrentPhase => CurrentState;

        void IRoundHost.StartPhase(RoundPhase phase)
        {
            StartStateBase(phase);
        }

        void IRoundHost.ChangePhase(RoundPhase phase)
        {
            RequestStateChange(phase);
        }

        /// <summary>정규 라운드를 모두 클리어해 임무가 완수되었을 때, 확정된 클리어 보상 스냅샷을 실어 임무 완수 신호를 발행한다.</summary>
        void IRoundHost.PublishMissionCompleted()
        {
            RewardDefinition reward = Battlefield.Reward;

            // 보상 결손이면 "보상 확정" 계약이 성립하지 않으므로, 널을 확정값으로 성공처럼 전파하지 않고 즉시 드러낸다.
            if (reward == null)
            {
                throw new InvalidOperationException(
                    $"[RoundCoordinator] 전장 '{Battlefield.BattlefieldName}' 의 클리어 보상이 설정되지 않았다(임무 완수 보상 확정 불가).");
            }

            // 발행 순간의 보상 값을 복사한 불변 스냅샷으로 싣는다(원본 변경에도 확정값 불변).
            GlobalEventBus.Publish(new OnMissionCompletedEventDto(reward.mana, reward.experience));
        }

        void IRoundHost.PublishBattleWon()
        {
            GlobalEventBus.Publish(new OnBattleWinEventDto());
        }

        void IRoundHost.PublishBattleLost()
        {
            GlobalEventBus.Publish(new OnBattleLoseEventDto());
        }

        public void StartRound()
        {
            // 임무 완수(승리 확정) 판정은 정규 라운드가 최소 1개 있어야 정의된다. 0개 전장은 지원 대상이 아니므로 조용히 두지 않고 즉시 드러낸다.
            if (Battlefield.Rounds.Count < 1)
            {
                throw new InvalidOperationException(
                    $"[RoundCoordinator] 전장 '{Battlefield.BattlefieldName}' 에 정규 라운드가 없다(정규 라운드는 최소 1개 필요).");
            }

            Flow.Start();
        }

        /// <summary>현재 회차 인덱스에 해당하는 라운드 구성을 반환한다. 정규 범위 밖이면 엑스트라 기본 구성을 반환한다.</summary>
        public RoundDefinition GetCurrentRoundDefinition()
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
                        $"[RoundCoordinator] 엑스트라 비활성 전장에서 정규 범위를 벗어난 라운드 조회(RoundIndex={RoundIndex}, 정규 수={normalRoundCount}). 종료 분기 불변식이 깨졌다.");
                }

                // 엑스트라 활성인데 기본 구성이 비어 있으면 진행 불가한 데이터 셋업 오류다 — 빈 라운드로 진행하지 않고 즉시 중단한다.
                if (extra.baseRound == null || extra.baseRound.spawnEntries == null || extra.baseRound.spawnEntries.Count == 0)
                {
                    throw new InvalidOperationException(
                        $"[RoundCoordinator] 엑스트라 활성 전장 '{Battlefield.BattlefieldName}' 의 엑스트라 기본 라운드 구성이 비어 있다. 전장 데이터를 확인하라.");
                }

                return extra.baseRound;
            }
        }

        /// <summary>정비 중이면 전투 준비를 시작한다(인스펙터 onClick 연결).</summary>
        public void SetReady()
        {
            Flow.RequestReady();
        }

        /// <summary>엑스트라 라운드 진행 중 플레이어가 '클리어 확정 후 퇴장'을 확정했을 때 호출된다. 승리(클리어 확정)로 전장을 종료한다.</summary>
        public void ConfirmExtraClearAndExit()
        {
            // 이미 끝난 뒤의 재호출은 승리 이벤트 중복을 부르므로 배선 이상으로 보고 거부한다.
            if (!Flow.TryExitWithVictory())
            {
                Debug.LogError(
                    $"[RoundCoordinator] '클리어 확정 후 퇴장'이 부적합 상태에서 호출되었다(페이즈={CurrentState}, 엑스트라 서수={CurrentExtraOrdinal}, RoundIndex={RoundIndex}). 승리 종료로 전이하지 않는다.");
            }
        }

        // 라운드의 모든 침략자가 처치되었을 때
        private void OnAggressorAllCompleted(RoundAggressorCompletedEventDto _)
        {
            Flow.WinCombat();
        }

        // 침략자가 왼쪽 끝에 도달하여 라운드 실패
        private void OnRoundLose(OnRoundLoseEventDto _)
        {
            Flow.LoseCombat();
        }

        /// <summary>대기 시간이 지나면 페이즈 완료를 입력한다. 취소되었거나 새 대기로 바뀌었으면 입력하지 않는다.</summary>
        private async UniTaskVoid CompletePhaseAfterDelayAsync(float seconds, Action complete)
        {
            CancelPhaseDelay();
            var delay = new CancellationTokenSource();
            _phaseDelay = delay;

            bool isCanceled = await UniTask.Delay(TimeSpan.FromSeconds(seconds), cancellationToken: delay.Token)
                .SuppressCancellationThrow();

            if (!isCanceled && _phaseDelay == delay)
            {
                // 완료 입력이 곧바로 다음 대기를 시작할 수 있어 먼저 정리한다.
                _phaseDelay = null;
                delay.Dispose();
                complete();
            }
        }

        private void CancelPhaseDelay()
        {
            CancellationTokenSource delay = _phaseDelay;
            _phaseDelay = null;
            if (delay != null)
            {
                delay.Cancel();
                delay.Dispose();
            }
        }
    }
}
