using System.Collections.Generic;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Units.Infrastructure.Contracts
{
    /// <summary>플레이어가 소환한 유닛.</summary>
    public class SummonedUnit : Unit, IStateListener<UnitActionState>
    {
        [SerializeField] private Draggable2D draggable;

        /// <summary>지금 놓인 곳. 배치가 확정한 결과이며 배치의 원본은 아니다.</summary>
        public Placement Placement { get; private set; }

        public int Star => StatSheet.Star;

        public int Reinforcement => StatSheet.Reinforcement;

        private readonly List<SynergyAsset> _synergies = new();
        private EventBus _events;

        /// <summary>런타임에 부여된 시너지 목록. 시너지 시스템이 조회한다.</summary>
        public IReadOnlyList<SynergyAsset> Synergies => _synergies;

        /// <summary>풀이 객체를 만들 때 Awake보다 먼저 한 번 부른다.</summary>
        public void SetDependencies(EventBus events)
        {
            _events = events;
        }

        /// <summary>
        /// 이번 스폰의 시너지 전체를 정한다. 소환수 스폰 시 SynergyCoordinator가 호출한다.
        /// 풀에서 다시 나온 객체에 이전 소환수의 시너지가 섞이지 않도록 추가하지 않고 바꾼다.
        /// </summary>
        public void SetSynergies(IEnumerable<SynergyAsset> synergies)
        {
            _synergies.Clear();
            _synergies.AddRange(synergies);
        }

        /// <summary>지정한 시너지를 보유하고 있는지 확인한다.</summary>
        public bool HasSynergy(SynergyAsset definition)
        {
            return _synergies.Contains(definition);
        }

        /// <summary>합성이 호출한다. 성급을 한 단계 올린다.</summary>
        public void UpgradeStar()
        {
            StatSheet.UpgradeStar();
        }

        /// <summary>합성이 호출한다. 강화 수치를 더한다.</summary>
        public void Reinforce(int amount)
        {
            StatSheet.Reinforce(amount);
        }

        /// <summary>배치가 정한 칸에 세운다. 알림은 배치가 함께 바뀐 소환수를 모아 보낸다.</summary>
        public void ShowPlacement(Placement placement, Vector3 position)
        {
            Placement = placement;
            draggable.MoveTo(position);
        }

        private void OnEnable()
        {
            draggable.OnDragStart += NotifyDragStart;
            draggable.OnDragEnd += NotifyDragEnd;
            draggable.OnDragCancel += NotifyDragCancel;
            ActionStateController.RegisterListener(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            // 컴포넌트가 꺼지는 순서와 관계없이 끊긴 드래그를 구독이 끝나기 전에 알린다.
            draggable.CancelDrag();

            // 다음 소환이 알려지기 전에 이전 소환수의 시너지가 보이지 않게 한다.
            _synergies.Clear();
            draggable.OnDragStart -= NotifyDragStart;
            draggable.OnDragEnd -= NotifyDragEnd;
            draggable.OnDragCancel -= NotifyDragCancel;
            ActionStateController.UnregisterListener(this);
        }

        // ── IStateListener<UnitActionState> ──

        /// <summary>Waiting 진입 시 HP를 전부 회복한다.</summary>
        void IStateListener<UnitActionState>.OnStateEnter(UnitActionState stateType)
        {
            if (stateType == UnitActionState.Waiting)
            {
                StatSheet.RecoverFullHealth();
            }
        }

        void IStateListener<UnitActionState>.OnStateRun(UnitActionState stateType) { }
        void IStateListener<UnitActionState>.OnStateExit(UnitActionState stateType) { }

        private void NotifyDragStart()
        {
            _events.Publish(new SummonedUnitDragged(this, DragState.DragStart));
        }

        private void NotifyDragEnd()
        {
            _events.Publish(new SummonedUnitDragged(this, DragState.DragEnd));
        }

        private void NotifyDragCancel()
        {
            _events.Publish(new SummonedUnitDragged(this, DragState.DragCancel));
        }
    }
}
