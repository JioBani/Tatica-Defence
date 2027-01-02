using System;
using System.Collections.Generic;
using System.Threading;
using Common.Scripts.SceneTransfer;
using Cysharp.Threading.Tasks;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Battle.Waves.Infrastructure.Contracts;
using Tatica.Content.Battlefields;
using Tatica.Content.Battlefields.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.Rounds.Infrastructure.Contracts
{
    /// <summary>
    /// 라운드 진행을 씬에 연결한다. 전장 에셋, 대기 시간, 전역 이벤트와 페이즈 리스너를 맡는다.
    /// 페이즈·회차·패배의 원본과 전환 순서는 RoundFlow에 있다.
    /// </summary>
    public class RoundCoordinator : MonoBehaviour, IRoundHost
    {
        static RoundCoordinator _instance;
        static bool _quitting;

        [SerializeField] private RoundPhase showState; // 인스펙터 노출용

        [Header("Phase Transition Times")]
        [SerializeField] private float readyPhaseDuration = 3f;
        [SerializeField] private float endPhaseDuration = 3f;

        private readonly SafeIterationList<IStateListener<RoundPhase>> _listeners = new();

        private IRoundControl _flow;

        // 다른 컴포넌트의 Awake·OnEnable이 먼저 실행되어도 조회와 구독이 가능하도록 처음 쓸 때 만든다.
        private IRoundControl Flow => _flow ??= CreateFlow();

        /// <summary>다른 기능이 읽는 라운드 진행.</summary>
        public IRoundFlow Rounds => Flow;

        public RoundPhase CurrentState => Flow.CurrentPhase;

        /// <summary>1부터 세는 현재 회차. 시작 전에는 0이고, 엑스트라는 정규 마지막 회차에 이어서 센다.</summary>
        public int RoundNumber => Flow.RoundNumber;

        /// <summary>현재 회차에서 1부터 세는 시도. 재도전할 때만 오른다.</summary>
        public int AttemptNumber => Flow.AttemptNumber;

        /// <summary>진행 중인 전투. 전투 단계가 아니면 None이다.</summary>
        public BattleAttempt CurrentBattle => Flow.CurrentBattle;

        public IRoundValue<int> RoundFailCount => Flow.FailureCount;

        /// <summary>엑스트라 구간에 진입했는지 여부. 엑스트라 전용 UI('클리어 확정 후 퇴장' 버튼 등)의 노출 제어에 구독된다.</summary>
        public IRoundValue<bool> IsExtraRoundActive => Flow.IsExtraActive;

        /// <summary>이번 전장에서 앞으로 더 허용되는 패배 횟수를 반환한다. 엑스트라 구간에서는 0이다.</summary>
        public int RemainingFailCount => Flow.RemainingFailureCount;

        /// <summary>현재 라운드가 엑스트라면 0-기반 서수를, 정규면 -1 을 반환한다.</summary>
        public int CurrentExtraOrdinal => Flow.ExtraOrdinal;

        /// <summary>전장이 끝날 때 확정한 결과. 끝나기 전에는 null이다. 화면을 다시 열 때도 이 값을 읽는다.</summary>
        public BattleResult Result => Flow.Result;

        private IDisposable _waveClearedSubscription;
        private IDisposable _summonerDownedSubscription;

        /// <summary>진행 중인 페이즈 대기. 페이즈는 한 번에 하나이므로 새 대기가 이전 대기를 대신한다.</summary>
        private CancellationTokenSource _phaseDelay;

        /// <summary>OnEnable과 OnDisable 사이인지 나타낸다. 꺼진 동안에는 대기를 시작하지 않는다.</summary>
        private bool _isRunning;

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

        private BattlefieldDefinition _battlefield;
        private IReadOnlyDictionary<int, UnitLoadoutAsset> _invaderLoadouts;

        /// <summary>이번 전장의 정의. 처음 읽을 때 SceneTransferStore가 전달한 에셋에서 한 번 만들어 전장이 끝날 때까지 쓴다.</summary>
        public BattlefieldDefinition Battlefield => _battlefield ??= BattlefieldSource.CreateDefinition();

        private static BattlefieldAsset BattlefieldSource => SceneTransferStore.Instance.selectedBattlefield.Get();

        private IRoundControl CreateFlow()
        {
            IRoundFlowFactory factory = GetComponent<IRoundFlowFactory>()
                ?? throw new InvalidOperationException($"[RoundCoordinator] '{name}'에 IRoundFlowFactory 컴포넌트가 없어 라운드를 진행할 수 없다.");
            return factory.Create(this);
        }

        private void Start()
        {
            StartRound();
        }

        private void OnEnable()
        {
            // 침략자 모두 처치 이벤트 구독
            _waveClearedSubscription =
                GlobalEventBus.Subscribe<WaveCleared>(HandleWaveCleared);

            // 라운드 실패 이벤트 구독
            _summonerDownedSubscription = GlobalEventBus.Subscribe<SummonerDowned>(HandleSummonerDowned);

            // 꺼지면서 취소한 대기만 다시 건다. 페이즈는 그대로이므로 리스너에 다시 알리지 않는다.
            _isRunning = true;
            RestartPhaseDelay();
        }

        private void OnDisable()
        {
            _isRunning = false;
            _waveClearedSubscription?.Dispose();
            _waveClearedSubscription = null;
            _summonerDownedSubscription?.Dispose();
            _summonerDownedSubscription = null;
            CancelPhaseDelay();
        }

        private void Update()
        {
            RoundPhase phase = CurrentState;
            showState = phase;

            foreach (IStateListener<RoundPhase> listener in _listeners)
            {
                listener.OnStateRun(phase);
            }
        }

        /// <summary>페이즈 리스너를 등록한다. 이미 등록된 리스너는 무시한다.</summary>
        public void RegisterListener(IStateListener<RoundPhase> listener)
        {
            if (listener != null && !_listeners.Contains(listener))
            {
                _listeners.Add(listener);
            }
        }

        public void UnregisterListener(IStateListener<RoundPhase> listener)
        {
            if (listener != null)
            {
                _listeners.Remove(listener);
            }
        }

        // IRoundHost 명시적 구현
        void IRoundHost.NotifyPhaseExited(RoundPhase phase)
        {
            foreach (IStateListener<RoundPhase> listener in _listeners)
            {
                listener.OnStateExit(phase);
            }
        }

        void IRoundHost.NotifyPhaseEntered(RoundPhase phase)
        {
            Debug.Log($"[RoundCoordinator] 페이즈 진입: {phase}(회차={RoundNumber}, 시도={AttemptNumber}, 누적 패배={RoundFailCount.Value})");
            RestartPhaseDelay();

            foreach (IStateListener<RoundPhase> listener in _listeners)
            {
                listener.OnStateEnter(phase);
            }
        }

        BattleReward IRoundHost.ReadReward()
        {
            RewardDefinition reward = Battlefield.Reward;

            // 보상 결손이면 "보상 확정" 계약이 성립하지 않으므로, 널을 확정값으로 성공처럼 전파하지 않고 즉시 드러낸다.
            if (reward == null)
            {
                throw new InvalidOperationException(
                    $"[RoundCoordinator] 전장 '{Battlefield.Name}' 의 클리어 보상이 설정되지 않았다(임무 완수 보상 확정 불가).");
            }

            return new BattleReward(reward.Mana, reward.Experience);
        }

        void IRoundHost.PublishMissionCompleted(BattleReward reward)
        {
            GlobalEventBus.Publish(new MissionCompleted(reward.Mana, reward.Experience));
        }

        void IRoundHost.PublishBattleWon()
        {
            GlobalEventBus.Publish(new BattleWon());
        }

        void IRoundHost.PublishBattleLost()
        {
            GlobalEventBus.Publish(new BattleLost());
        }

        public void StartRound()
        {
            int normalRoundCount = Battlefield.Rounds.Count;

            // 임무 완수(승리 확정) 판정은 정규 라운드가 최소 1개 있어야 정의된다. 0개 전장은 지원 대상이 아니므로 조용히 두지 않고 즉시 드러낸다.
            if (normalRoundCount < 1)
            {
                throw new InvalidOperationException(
                    $"[RoundCoordinator] 전장 '{Battlefield.Name}' 에 정규 라운드가 없다(정규 라운드는 최소 1개 필요).");
            }

            // 침략자 ID가 겹친 전장은 정비에 들어가기 전에 막는다. 전투 중에 드러나면 스폰이 모두 실패해 승리로 처리될 수 있다.
            _invaderLoadouts = BattlefieldSource.CreateInvaderLoadouts();

            if (!Flow.TryStart(normalRoundCount, Battlefield.ExtraRounds.IsEnabled))
            {
                Debug.LogError($"[RoundCoordinator] 이미 시작한 전장을 다시 시작하려 했다(페이즈={CurrentState}, 회차={RoundNumber}). 진행 상태를 유지한다.");
            }
        }

        /// <summary>현재 회차의 라운드 구성을 반환한다. 엑스트라 구간이면 엑스트라 기본 구성을 반환한다.</summary>
        public RoundDefinition GetCurrentRoundDefinition()
        {
            if (!Flow.HasStarted)
            {
                throw new InvalidOperationException("[RoundCoordinator] 전장을 시작하기 전에는 현재 라운드 구성이 없다.");
            }

            if (Flow.DefinitionIndex >= 0)
            {
                return Battlefield.Rounds[Flow.DefinitionIndex];
            }

            // 엑스트라 활성인데 기본 구성이 비어 있으면 진행 불가한 데이터 셋업 오류다 — 빈 라운드로 진행하지 않고 즉시 중단한다.
            RoundDefinition baseRound = Battlefield.ExtraRounds.BaseRound;
            if (baseRound.Spawns.Count == 0)
            {
                throw new InvalidOperationException(
                    $"[RoundCoordinator] 엑스트라 활성 전장 '{Battlefield.Name}' 의 엑스트라 기본 라운드 구성이 비어 있다. 전장 데이터를 확인하라.");
            }

            return baseRound;
        }

        /// <summary>전장 정의에 나온 침략자의 프리팹과 이미지를 찾을 출전 구성. 전장을 시작한 뒤에 쓰며, 이 전장에 나오지 않는 유닛이면 예외를 던진다.</summary>
        public UnitLoadoutAsset GetInvaderLoadout(int unitDefinitionId)
        {
            return _invaderLoadouts[unitDefinitionId];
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
                    $"[RoundCoordinator] '클리어 확정 후 퇴장'이 부적합 상태에서 호출되었다(페이즈={CurrentState}, 엑스트라 서수={CurrentExtraOrdinal}, 회차={RoundNumber}). 승리 종료로 전이하지 않는다.");
            }
        }

        // 라운드의 모든 침략자가 처치되었을 때
        private void HandleWaveCleared(WaveCleared _)
        {
            Flow.WinCombat();
        }

        // 소환술사가 다운되어 라운드 실패
        private void HandleSummonerDowned(SummonerDowned _)
        {
            Flow.LoseCombat();
        }

        /// <summary>이전 대기를 취소하고, 현재 페이즈가 시간으로 끝나면 그 대기를 처음부터 시작한다.</summary>
        private void RestartPhaseDelay()
        {
            CancelPhaseDelay();
            if (!_isRunning)
            {
                return;
            }

            switch (CurrentState)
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

        /// <summary>대기 시간이 지나면 페이즈 완료를 입력한다. 취소되었거나 새 대기로 바뀌었으면 입력하지 않는다.</summary>
        private async UniTaskVoid CompletePhaseAfterDelayAsync(float seconds, Action complete)
        {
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
