using System;
using System.Collections.Generic;
using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Deployment.Domain;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Fusion.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Deployment.Application
{
    /// <summary>
    /// 배치의 순서를 정한다. 조건을 확인하고 점유를 확정한 뒤 화면에 세우고 마지막에 알린다.
    /// 교환은 두 소환수를 모두 옮긴 뒤 한 번만 알리므로 구독자는 한쪽만 옮긴 상태를 읽지 않는다.
    /// </summary>
    public sealed class DeploymentFlow : IDeployment
    {
        private readonly DeploymentBoard _board;
        private readonly IDeployedUnits _units;
        private readonly IDeploymentConditions _conditions;
        private readonly IUnitFusion _fusion;

        private bool _isNotifying;

        /// <param name="cells">위치가 앞서는 순서로 늘어놓은 모든 칸.</param>
        public DeploymentFlow(
            IEnumerable<CellId> cells, IDeployedUnits units, IDeploymentConditions conditions, IUnitFusion fusion)
        {
            _board = new DeploymentBoard(cells ?? throw new ArgumentNullException(nameof(cells)));
            _units = units ?? throw new ArgumentNullException(nameof(units));
            _conditions = conditions ?? throw new ArgumentNullException(nameof(conditions));
            _fusion = fusion ?? throw new ArgumentNullException(nameof(fusion));
        }

        public bool HasBenchSpace => _board.FindEmptyBenchSlot().HasValue;

        public int GetCount(Placement placement)
        {
            return _board.GetCount(placement);
        }

        public CellId? FindCell(UnitSpawnId unit)
        {
            return _board.FindCell(unit);
        }

        public UnitSpawnId FindOccupant(CellId cell)
        {
            return _board.FindOccupant(cell);
        }

        public int GetOrder(UnitSpawnId unit)
        {
            return _board.GetOrder(unit);
        }

        public bool TryPlace(UnitSpawnId unit, CellId target, out DeploymentFailure failure)
        {
            failure = Check(unit, target);
            if (failure == DeploymentFailure.None && !TryEnhance(unit, target))
            {
                Move(unit, target);
            }
            return failure == DeploymentFailure.None;
        }

        public Action AddToBench(UnitSpawnId unit)
        {
            CellId? slot = _board.FindEmptyBenchSlot();
            if (!slot.HasValue)
            {
                throw new InvalidOperationException("빈 대기석이 없다.");
            }

            _board.Add(unit, slot.Value);
            return _units.Show(new[] { new UnitPlacement(unit, slot.Value) });
        }

        public void Remove(UnitSpawnId unit)
        {
            _board.Remove(unit);
        }

        private DeploymentFailure Check(UnitSpawnId unit, CellId target)
        {
            CellId? current = _board.FindCell(unit);
            DeploymentFailure result = DeploymentFailure.None;
            if (_isNotifying || _fusion.IsProcessing)
            {
                result = DeploymentFailure.InProgress;
            }
            else if (!_conditions.IsMaintenance)
            {
                result = DeploymentFailure.NotInMaintenance;
            }
            else if (!current.HasValue)
            {
                result = DeploymentFailure.UnitNotFound;
            }
            else if (!_board.Contains(target))
            {
                result = DeploymentFailure.CellNotFound;
            }
            else if (current.Value.Equals(target))
            {
                result = DeploymentFailure.SameCell;
            }
            else if (_board.WouldIncreaseDeployed(unit, target)
                && _board.GetCount(Placement.Battlefield) >= _conditions.DeploymentLimit)
            {
                result = DeploymentFailure.LimitReached;
            }
            return result;
        }

        /// <summary>강화는 전장 칸에 놓을 때만 일어난다. 대기석에서는 항상 자리를 바꾼다.</summary>
        private bool TryEnhance(UnitSpawnId unit, CellId target)
        {
            UnitSpawnId occupant = _board.FindOccupant(target);
            return target.Placement == Placement.Battlefield && occupant.IsValid && _fusion.TryEnhance(unit, occupant);
        }

        private void Move(UnitSpawnId unit, CellId target)
        {
            Action announce = _units.Show(_board.Move(unit, target));
            _isNotifying = true;
            try
            {
                announce();
            }
            finally
            {
                _isNotifying = false;
            }
        }
    }
}
