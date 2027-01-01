using System;
using System.Collections.Generic;
using Common.Data.Synergies;
using Common.Data.Units.UnitLoadOuts;
using Common.Scripts.Draggable;
using Common.Scripts.DynamicRepeater;
using Common.Scripts.GlobalEventBus;
using Common.Scripts.StateBase;
using Scenes.Battle.Feature.Events;
using Tatica.Battle.Units.Domain.Contracts;
using UnityEngine;

namespace Scenes.Battle.Feature.Unit.Defenders
{
    public class Defender : Units.Unit, IStateListener<UnitActionState>
    {
        [SerializeField] private Draggable2D draggable;
        public Placement Placement { get; private set; }

        public int Star => StatSheet.Star;

        public int Reinforcement => StatSheet.Reinforcement;

        private readonly List<SynergyAsset> _synergies = new();

        /// <summary>런타임에 부여된 시너지 목록. 시너지 시스템이 조회한다.</summary>
        public IReadOnlyList<SynergyAsset> Synergies => _synergies;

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

        private void OnEnable()
        {
            draggable.OnDragStart += NotifyDragStart;
            draggable.OnDragEnd += NotifyDragEnd;
            ActionStateController.RegisterListener(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            // 풀로 돌아간 뒤에도 칸의 점유자로 남으면 다음에 놓는 소환수가 이 객체와 교환하려 한다.
            draggable.LeaveDropZone();

            // 다음 소환이 알려지기 전에 이전 소환수의 시너지가 보이지 않게 한다.
            _synergies.Clear();
            draggable.OnDragStart -= NotifyDragStart;
            draggable.OnDragEnd -= NotifyDragEnd;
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

        //TODO: DefenerDragger 로 Dragger2D 상속해서 만드는게 나을듯
        private void NotifyDragStart()
        {
            GlobalEventBus.Publish(new OnDefenderDragEventDto(this, DragState.DragStart));
        }

        private void NotifyDragEnd()
        {
            GlobalEventBus.Publish(new OnDefenderDragEventDto(this, DragState.DragEnd));
        }

        /// <param name="isSwapPending">이 자리에 있던 소환수의 이동이 바로 이어지면 true.</param>
        public void OnDrop(Placement placement, bool isSwapPending = false)
        {
            Placement = placement;
            GlobalEventBus.Publish(new OnDefenderPlacementChangedEventDto(this, placement, isSwapPending));
        }

        /// <summary>빈 대기석에 놓는다. 알림은 NotifyPlacement로 따로 보낸다.</summary>
        public void PlaceOnBench(ExclusiveDropZone2D bench)
        {
            draggable.PlaceIn(bench);
            Placement = Placement.WaitingArea;
        }

        public void NotifyPlacement()
        {
            GlobalEventBus.Publish(new OnDefenderPlacementChangedEventDto(this, Placement, false));
        }

        /// <summary>놓인 칸을 알리지 않고 비운다.</summary>
        public void LeaveBoard()
        {
            draggable.LeaveDropZone();
        }
    }
}