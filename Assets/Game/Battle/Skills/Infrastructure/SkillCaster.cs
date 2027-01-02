using System;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Battle.Skills.Infrastructure.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Skills;
using Tatica.Content.Skills.Infrastructure;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;

// ─────────────────────────────────────────────
// SkillCaster: 유닛의 스킬 쿨다운 관리 및 캐스트 실행을 담당한다.
// ─────────────────────────────────────────────
namespace Tatica.Battle.Skills.Infrastructure
{
    public class SkillCaster : MonoBehaviour,
        IStateListener<RoundPhase>, IStateListener<UnitActionState>, ISkillHost, ISkillDependencyReceiver
    {
        [SerializeField] private Unit unit; // 이 스킬 실행기를 가진 유닛 참조
        [SerializeField] private AttackSource attacker; // 공격자(타겟을 가진 컴포넌트)
        /// <summary>다운 상태 진입 시 스킬 차단을 위한 상태 머신 참조</summary>
        [SerializeField] private ActionStateController actionStateController;
        private SkillDefinition _definition; // 이번 스폰에 쓰는 스킬 설정
        private Timer _skillTimer; // 쿨타임 타이머
        private TimerScheduler _timerOwner; // _skillTimer를 만든 스케줄러. 해제도 이 객체에 요청한다.
        private bool _isSkillReady = false; // 스킬 사용 가능 여부
        private ISkillCasting _casting;
        private TimerScheduler _timerScheduler;
        private ISkillFactory _skillFactory;
        private RoundCoordinator _roundCoordinator; // 리스너를 등록한 라운드. 해제도 이 객체에 요청한다.

        /// <inheritdoc/>
        public void SetDependencies(TimerScheduler timerScheduler, ISkillFactory skillFactory)
        {
            if (timerScheduler == null)
            {
                throw new ArgumentNullException(nameof(timerScheduler));
            }
            if (skillFactory == null)
            {
                throw new ArgumentNullException(nameof(skillFactory));
            }

            _timerScheduler = timerScheduler;
            _skillFactory = skillFactory;
        }

        private void Awake()
        {
            // 컴포넌트 초기화: 같은 게임오브젝트의 Unit 컴포넌트를 가져옴
            unit = GetComponent<Unit>();

            // IStateListener 등록
            _roundCoordinator = RoundCoordinator.Instance;
            _roundCoordinator.RegisterListener(this);
            actionStateController.RegisterListener(this);
        }

        private void OnEnable()
        {
            // 유닛 스폰 이벤트 등록
            unit.OnSpawnEvent += OnSpawn;
        }

        private void OnDisable()
        {
            // 이벤트 해제 정리
            unit.OnSpawnEvent -= OnSpawn;
            ReleaseSkill();
        }

        // IStateListener 명시적 구현
        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Combat)
            {
                OnEnterCombat();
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
                OnExitCombat();
            }
        }

        private void OnDestroy()
        {
            // 씬 언로드(재도전 재로드 등) 시 참조 대상이 먼저 파괴될 수 있어 존재를 확인한다.
            if (_roundCoordinator != null)
            {
                _roundCoordinator.UnregisterListener(this);
            }
            if (actionStateController != null)
            {
                actionStateController.UnregisterListener(this);
            }
        }

        // IStateListener<UnitActionState> 명시적 구현
        /// <summary>
        /// 유닛이 Downed 상태에 진입하면 스킬 사용을 차단하고 타이머를 정지한다.
        /// 이미 쏜 공격이 나중에 끝나도 타이머를 재개하지 않는다.
        /// </summary>
        void IStateListener<UnitActionState>.OnStateEnter(UnitActionState stateType)
        {
            if (stateType == UnitActionState.Downed)
            {
                _casting?.Abandon();
                _skillTimer?.Stop();
                _isSkillReady = false;
            }
        }

        void IStateListener<UnitActionState>.OnStateRun(UnitActionState stateType) { }

        void IStateListener<UnitActionState>.OnStateExit(UnitActionState stateType) { }

        private void Update()
        {
            // 전투가 끝나면 쿨타임이 초기화되어 정비 중에도 준비 상태이므로 전투 여부를 함께 본다.
            if (_casting != null && _isSkillReady && _roundCoordinator.CurrentBattle.IsActive
                && actionStateController.CurrentState != UnitActionState.Downed && _casting.CanCast)
            {
                _casting.Cast();
            }
        }

        private void OnSpawn(Unit _)
        {
            // 유닛 스폰 시 초기화 수행
            Initialize();
        }

        private void Initialize()
        {
            // 반환 없이 다시 스폰되어도 이전 스폰의 스킬과 타이머가 남지 않게 한다.
            ReleaseSkill();

            // 스킬 데이터가 없으면 초기화를 건너뛴다 (스킬 미사용 유닛).
            SkillAsset skillAsset = unit.Loadout.Skill;
            if (skillAsset != null)
            {
                // 지원하지 않는 스킬이면 여기서 예외가 나므로 타이머와 구독보다 먼저 만든다.
                SkillDefinition definition = skillAsset.CreateDefinition();
                _casting = _skillFactory.Create(definition, this);
                _definition = definition;

                _timerOwner = _timerScheduler;
                _skillTimer = _timerOwner.Make(
                    CalculateCoolTime(unit.Stats.CooldownReduction.CurrentValue), SetSkillReady);

                unit.Stats.CooldownReduction.OnChange += OnCooldownReductionChanged;
            }
        }

        /// <summary>이번 스폰이 가진 스킬, 쿨타임 구독과 타이머를 함께 해제한다. 해제할 것이 없으면 아무 일도 하지 않는다.</summary>
        private void ReleaseSkill()
        {
            _isSkillReady = false;

            // 날아가던 투사체가 늦게 끝나도 다음 스폰의 타이머를 재개하지 않게 한다.
            _casting?.Abandon();
            _casting = null;

            if (_skillTimer != null)
            {
                unit.Stats.CooldownReduction.OnChange -= OnCooldownReductionChanged;
                _timerOwner.Delete(_skillTimer);
                _skillTimer = null;
                _timerOwner = null;
            }

            _definition = null;
        }

        private void OnEnterCombat()
        {
            if (_skillTimer != null)
            {
                // Start()가 OnTimeOutChange 콜백을 발사하여 _isSkillReady를 false로 설정하므로,
                // Start() 호출 후 _isSkillReady를 true로 오버라이드하여 즉시 사용 가능하게 한다.
                _skillTimer.Start();
                _isSkillReady = true;
            }
        }

        private void OnExitCombat()
        {
            ResetCooldown();
        }

        /// <summary>
        /// 스킬 쿨다운을 초기화하여 즉시 사용 가능 상태로 만든다. 그 전에 쏜 공격이 끝나도 타이머를 재개하지 않는다.
        /// 라운드 종료 시 호출된다. (기획서 2.1.1: 라운드 간 상태 관리)
        /// </summary>
        public void ResetCooldown()
        {
            _casting?.Abandon();
            if (_skillTimer != null)
            {
                // Stop()이 OnTimeOutChange 콜백을 발사하여 _isSkillReady를 false로 설정하므로,
                // Stop() 호출 후 _isSkillReady를 true로 오버라이드한다.
                _skillTimer.Stop();
                _isSkillReady = true;
            }
        }

        /// <summary>
        /// 쿨타임 감소 스탯 변경 시 유효 쿨타임을 재계산하여 타이머에 반영한다.
        /// </summary>
        private void OnCooldownReductionChanged(float newReduction)
        {
            _skillTimer.SetMaxTime(CalculateCoolTime(newReduction));
        }

        private float CalculateCoolTime(float reduction)
        {
            return _definition.CoolTimeSeconds * (1f - Mathf.Clamp01(reduction));
        }

        // 스킬 타임아웃에 따라 스킬 사용 가능여부 변경
        private void SetSkillReady(bool isTimeout, float _)
        {
            _isSkillReady = isTimeout;
        }

        // ISkillHost 명시적 구현
        bool ISkillCasterState.HasTarget => attacker.Victim != null;

        void ISkillMessageView.ShowMessage(string text)
        {
            BubbleMessageSpawner.Instance.SpawnAtWorld(text, attacker.transform.position);
        }

        void ISkillHost.Launch(ShotRequest request, Action onEnded)
        {
            attacker.Launch(attacker.Victim, request, onEnded);
        }

        void ISkillHost.HandleCastStarted()
        {
            // 스킬 캐스트시 타이머 정지
            _skillTimer.Reset();
        }

        void ISkillHost.HandleCastEnded()
        {
            // 적중하지 못하고 끝난 시전도 쿨타임을 시작한다.
            _skillTimer.Resume();
        }
    }
}
