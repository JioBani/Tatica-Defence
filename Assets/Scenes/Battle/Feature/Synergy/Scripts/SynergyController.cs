// ─────────────────────────────────────────────
// SynergyController: 시너지별 효과 적용 행동을 정의하는 추상 클래스.
// GlobalEventBus를 직접 구독하여 Defender 배치 변경 및 판매에 반응한다.
// 자기 시너지의 전장 Defender 목록, 카운트·티어 재계산, SSE 부여/해제를 일원 관리한다.
// 새 시너지 추가 시 이 클래스를 상속하는 구체 Controller를 만들고 SynergyControllerFactory에 등록한다.
// ─────────────────────────────────────────────
using System;
using System.Collections.Generic;
using Common.Data.Synergies;
using Common.Scripts.GlobalEventBus;
using Common.Scripts.StatusEffect;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Rounds;
using Scenes.Battle.Feature.Rounds.Phases;
using Scenes.Battle.Feature.Unit.Defenders;
using UnityEngine;

namespace Scenes.Battle.Feature.Synergy
{
    /// <summary>
    /// 시너지별 효과 적용 행동을 정의하는 추상 클래스.
    /// GlobalEventBus를 구독하여 Defender 배치 변경과 판매에 자체적으로 반응하고,
    /// 카운트·티어 재계산 및 SSE 부여/해제를 일원 관리한다.
    /// </summary>
    public abstract class SynergyController : IDisposable
    {
        /// <summary>이 시너지의 카운트·티어 상태.</summary>
        protected SynergyActivation Activation { get; }

        /// <summary>이 시너지의 정의 데이터.</summary>
        protected SynergyDefinitionData Definition => Activation.Definition;

        /// <summary>이 시너지에 해당하는 전장 Defender 목록.</summary>
        private readonly List<Defender> _synergyDefenders = new();

        /// <summary>SSE가 부여된 Defender와 해당 SSE 인스턴스의 매핑. 퇴장 시 RemoveImmediate에 사용한다.</summary>
        private readonly Dictionary<Defender, SynergyStatusEffect> _appliedDefenders = new();

        /// <summary>전투 중 시너지 지속 불변식의 위반 여부 판정기.</summary>
        private readonly SynergyCombatPersistenceGuard _combatPersistenceGuard = new();

        protected SynergyController(SynergyActivation activation)
        {
            Activation = activation;
            Activation.OnTierActivated += HandleTierActivated;
            Activation.OnTierDeactivated += HandleTierDeactivated;
            GlobalEventBus.Subscribe<OnDefenderPlacementChangedEventDto>(HandlePlacementChanged);
            GlobalEventBus.Subscribe<OnDefenderChangedEventDto>(HandleDefenderChanged);
        }

        /// <summary>이벤트 구독을 해제한다. SynergyManager.OnDisable에서 호출한다.</summary>
        public void Dispose()
        {
            Activation.OnTierActivated -= HandleTierActivated;
            Activation.OnTierDeactivated -= HandleTierDeactivated;
            GlobalEventBus.Unsubscribe<OnDefenderPlacementChangedEventDto>(HandlePlacementChanged);
            GlobalEventBus.Unsubscribe<OnDefenderChangedEventDto>(HandleDefenderChanged);
        }

        /// <summary>이 시너지에 해당하는 SSE 인스턴스를 생성한다.</summary>
        protected abstract SynergyStatusEffect CreateSynergyStatusEffect();

        // ── 티어 이벤트 핸들러 ──

        /// <summary>시너지가 활성화될 때 호출된다.</summary>
        private void HandleTierActivated(SynergyTier tier)
        {
            ApplySSEToDefenders(_synergyDefenders);
        }

        /// <summary>시너지가 비활성화될 때 호출된다.</summary>
        private void HandleTierDeactivated()
        {
            // SSE는 ActiveTier 구독으로 자체 제거되므로, 추적만 초기화한다.
            _appliedDefenders.Clear();
            OnAfterDeactivated();
        }

        // ── Defender 이벤트 핸들러 ──
        //
        // 전투 중 시너지 지속 불변식:
        //   "전투 페이즈 동안 시너지 활성 티어는 정비에서 확정된 값으로 유지된다."
        // 시너지 효과(SSE)는 ActiveTier 구독 종속이라 티어가 유지되는 한 유지되고, 티어를 바꾸는 것은
        // 아래 두 재계산 트리거(배치 변경·판매)뿐이다. 두 트리거의 발생원(드래그 배치·판매·합성)이 모두
        // 정비 페이즈 전용으로 게이팅되어 있어 전투 중에는 도달하지 않는 것이 정상이다.
        // 따라서 전투 페이즈에서 이 경로가 실행되는 것 자체가 불변식 위반이며, 가드가 이를 드러낸다.

        /// <summary>Defender 배치 변경 시 호출된다.</summary>
        protected virtual void HandlePlacementChanged(OnDefenderPlacementChangedEventDto dto)
        {
            if (dto.defender.HasSynergy(Definition))
            {
                CheckCombatPersistenceInvariant("Defender 배치 변경");

                if (dto.placement == Placement.BattleArea)
                {
                    _synergyDefenders.Add(dto.defender);
                    Activation.Recalculate(CountUnique(_synergyDefenders));
                    GlobalEventBus.Publish(new OnSynergyRecalculatedEventDto(Activation));
                    ApplySSEToDefender(dto.defender);
                }
                else
                {
                    _synergyDefenders.Remove(dto.defender);
                    RemoveSSEFromDefender(dto.defender);
                    Activation.Recalculate(CountUnique(_synergyDefenders));
                    GlobalEventBus.Publish(new OnSynergyRecalculatedEventDto(Activation));
                }
            }
        }

        /// <summary>Defender 판매(Despawn) 시 호출된다.</summary>
        protected virtual void HandleDefenderChanged(OnDefenderChangedEventDto dto)
        {
            if (dto.Change == DefenderChanges.Despawn && _synergyDefenders.Remove(dto.Defender))
            {
                CheckCombatPersistenceInvariant("Defender 소멸(판매)");

                RemoveSSEFromDefender(dto.Defender);
                Activation.Recalculate(CountUnique(_synergyDefenders));
                GlobalEventBus.Publish(new OnSynergyRecalculatedEventDto(Activation));
            }
        }

        // ── 전투 중 지속 불변식 점검 ──

        /// <summary>시너지 재계산 트리거가 도달했을 때, 전투 중 지속 불변식 위반 여부를 점검한다.</summary>
        /// <param name="triggerName">재계산을 유발한 트리거. 위반 로그에 남겨 원인 추적에 쓴다.</param>
        private void CheckCombatPersistenceInvariant(string triggerName)
        {
            // 위반이더라도 기존 재계산 동작은 그대로 수행한다 — 본 가드는 회귀를 드러내기만 하고 런타임 동작을 바꾸지 않는다.
            if (RoundManager.Instance == null)
            {
                // 라운드 소유자 부재(씬 언로드 등)로 페이즈를 확정할 수 없다. 전투로 단정하면 오탐이므로
                // 위반으로 처리하지 않되, 정상 재계산 흐름에서는 기대되지 않는 경로이므로 조용히 넘기지 않는다.
                Debug.LogWarning($"[SynergyController] 라운드 페이즈를 확정할 수 없어 전투 중 시너지 지속 불변식을 점검하지 못했습니다. (시너지: {Definition.DisplayName}, 트리거: {triggerName})");
            }
            else
            {
                PhaseType currentPhase = RoundManager.Instance.CurrentState;

                if (_combatPersistenceGuard.IsRecalculationForbidden(currentPhase))
                {
                    Debug.LogError($"[SynergyController] 전투 페이즈 중 시너지 재계산이 발생했습니다 — 전투 중 시너지 지속 불변식 위반입니다. 전투 도중 시너지 효과가 끊길 수 있습니다. (시너지: {Definition.DisplayName}({Definition.Id}), 트리거: {triggerName})");
                }
            }
        }

        // ── SSE 부여/해제 ──

        /// <summary>
        /// 활성 상태이고 미적용 Defender에 SSE를 부여한다.
        /// 이미 적용된 Defender는 건너뛴다.
        /// </summary>
        private void ApplySSEToDefender(Defender defender)
        {
            if (Activation.ActiveTier.Value.HasValue && !_appliedDefenders.ContainsKey(defender))
            {
                SynergyStatusEffect effect = CreateSynergyStatusEffect();
                var context = new SynergyStatusEffectContext(Activation, Definition, defender);
                defender.StatusEffectController.Apply(effect, context);
                _appliedDefenders[defender] = effect;
            }
        }

        /// <summary>복수 Defender에 SSE를 일괄 부여한다.</summary>
        private void ApplySSEToDefenders(List<Defender> defenders)
        {
            foreach (Defender defender in defenders)
            {
                ApplySSEToDefender(defender);
            }
        }

        /// <summary>퇴장한 Defender에서 SSE를 즉시 제거한다.</summary>
        private void RemoveSSEFromDefender(Defender defender)
        {
            if (_appliedDefenders.Remove(defender, out SynergyStatusEffect sse))
            {
                defender.StatusEffectController.RemoveImmediate(sse);
            }
        }

        // ── 확장점 ──

        /// <summary>
        /// 시너지가 비활성화될 때 호출되는 자식 확장점.
        /// 추가 추적 상태 초기화가 필요한 구체 Controller가 오버라이드한다.
        /// </summary>
        protected virtual void OnAfterDeactivated() { }

        // ── 유틸리티 ──

        /// <summary>UnitDefinitionData.ID 기준으로 중복을 제거한 유니크 유닛 수를 반환한다.</summary>
        private int CountUnique(List<Defender> defenders)
        {
            if (defenders.Count == 0)
            {
                return 0;
            }

            HashSet<int> uniqueIds = new HashSet<int>();
            foreach (Defender defender in defenders)
            {
                uniqueIds.Add(defender.UnitLoadOutData.Unit.ID);
            }
            return uniqueIds.Count;
        }
    }
}
