using System;
using System.Collections.Generic;
using System.Linq;
using Common.Scripts.GlobalEventBus;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Unit.SummonedUnits;
using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Deployment.Domain.Contracts;
using UnityEngine;

namespace Tatica.Battle.Deployment.Infrastructure
{
    /// <summary>확정한 배치를 보유 소환수의 위치와 배치 이벤트로 나타낸다.</summary>
    public sealed class RosterDeployedUnits : IDeployedUnits
    {
        private readonly SummonedUnitRoster _roster;
        private readonly Func<CellId, Vector3> _getPosition;

        public RosterDeployedUnits(SummonedUnitRoster roster, Func<CellId, Vector3> getPosition)
        {
            _roster = roster;
            _getPosition = getPosition;
        }

        public Action Show(IReadOnlyList<UnitPlacement> placements)
        {
            (SummonedUnit unit, Placement placement)[] moved = placements
                .Select(placement => (_roster.Get(placement.Unit), placement.Cell.Placement)).ToArray();
            for (int position = 0; position < moved.Length; position++)
            {
                moved[position].unit.ShowPlacement(moved[position].placement, _getPosition(placements[position].Cell));
            }
            return () => GlobalEventBus.Publish(new OnSummonedUnitPlacementChangedEventDto(moved));
        }
    }
}
