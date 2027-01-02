using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Deployment.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.Deployment.Infrastructure
{
    /// <summary>확정한 배치를 보유 소환수의 위치와 배치 이벤트로 나타낸다.</summary>
    public sealed class RosterDeployedUnits : IDeployedUnits
    {
        private readonly SummonedUnitRoster _roster;
        private readonly Func<CellId, Vector3> _getPosition;
        private readonly EventBus _events;

        public RosterDeployedUnits(SummonedUnitRoster roster, Func<CellId, Vector3> getPosition, EventBus events)
        {
            _roster = roster;
            _getPosition = getPosition;
            _events = events;
        }

        public Action Show(IReadOnlyList<UnitPlacement> placements)
        {
            (SummonedUnit unit, Placement placement)[] moved = placements
                .Select(placement => (_roster.Get(placement.Unit), placement.Cell.Placement)).ToArray();
            for (int position = 0; position < moved.Length; position++)
            {
                moved[position].unit.ShowPlacement(moved[position].placement, _getPosition(placements[position].Cell));
            }
            return () => _events.Publish(new SummonedUnitPlacementChanged(moved));
        }
    }
}
