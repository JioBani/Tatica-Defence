using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Deployment.Domain
{
    /// <summary>
    /// 대기석과 전장 칸의 점유 원본. 생성 번호로 기억하므로 풀에서 다시 나온 객체가 이전 점유를 물려받지 않는다.
    /// </summary>
    public sealed class DeploymentBoard
    {
        private readonly Dictionary<CellId, int> _orders = new Dictionary<CellId, int>();
        private readonly Dictionary<CellId, UnitSpawnId> _occupants = new Dictionary<CellId, UnitSpawnId>();
        private readonly Dictionary<UnitSpawnId, CellId> _cells = new Dictionary<UnitSpawnId, CellId>();
        private readonly CellId[] _benchSlots;

        /// <param name="cells">위치가 앞서는 순서로 늘어놓은 모든 칸.</param>
        public DeploymentBoard(IEnumerable<CellId> cells)
        {
            foreach (CellId cell in cells)
            {
                _orders.Add(cell, _orders.Count);
            }
            _benchSlots = _orders.Keys.Where(cell => cell.Placement == Placement.Bench).OrderBy(cell => cell.Index).ToArray();
        }

        public bool Contains(CellId cell)
        {
            return _orders.ContainsKey(cell);
        }

        /// <summary>소환수가 놓인 칸. 놓이지 않았으면 null이다.</summary>
        public CellId? FindCell(UnitSpawnId unit)
        {
            return _cells.TryGetValue(unit, out CellId cell) ? cell : (CellId?)null;
        }

        /// <summary>칸을 차지한 소환수. 빈 칸이면 UnitSpawnId.None이다.</summary>
        public UnitSpawnId FindOccupant(CellId cell)
        {
            return _occupants.TryGetValue(cell, out UnitSpawnId unit) ? unit : UnitSpawnId.None;
        }

        /// <summary>번호가 가장 작은 빈 대기석. 모두 찼으면 null이다.</summary>
        public CellId? FindEmptyBenchSlot()
        {
            CellId? found = null;
            for (int position = 0; position < _benchSlots.Length && !found.HasValue; position++)
            {
                if (!_occupants.ContainsKey(_benchSlots[position]))
                {
                    found = _benchSlots[position];
                }
            }
            return found;
        }

        /// <summary>소환수가 놓인 칸의 위치 순서. 작을수록 앞선다.</summary>
        public int GetOrder(UnitSpawnId unit)
        {
            return _orders[GetCell(unit)];
        }

        public int GetCount(Placement placement)
        {
            return _cells.Values.Count(cell => cell.Placement == placement);
        }

        /// <summary>이 칸으로 옮기면 전장 소환수가 늘어나는지 여부. 전장 안의 이동과 교환은 늘리지 않는다.</summary>
        public bool WouldIncreaseDeployed(UnitSpawnId unit, CellId target)
        {
            return target.Placement == Placement.Battlefield
                && GetCell(unit).Placement != Placement.Battlefield
                && !_occupants.ContainsKey(target);
        }

        /// <summary>아직 놓이지 않은 소환수를 빈 칸에 놓는다.</summary>
        public void Add(UnitSpawnId unit, CellId cell)
        {
            if (!unit.IsValid || _cells.ContainsKey(unit))
            {
                throw new InvalidOperationException($"새로 놓을 수 없는 소환수다: {unit}");
            }
            if (!Contains(cell) || _occupants.ContainsKey(cell))
            {
                throw new InvalidOperationException($"빈 칸이 아니다: {cell}");
            }

            Put(unit, cell);
        }

        /// <summary>소환수를 옮긴다. 칸에 다른 소환수가 있으면 떠난 칸으로 보내 자리를 바꾼다.</summary>
        /// <returns>자리가 바뀐 소환수. 옮긴 소환수가 먼저 온다.</returns>
        public IReadOnlyList<UnitPlacement> Move(UnitSpawnId unit, CellId target)
        {
            CellId before = GetCell(unit);
            if (!Contains(target) || before.Equals(target))
            {
                throw new InvalidOperationException($"{unit}을 옮길 수 없는 칸이다: {target}");
            }

            UnitSpawnId other = FindOccupant(target);
            _occupants.Remove(before);
            Put(unit, target);
            var moved = new List<UnitPlacement> { new UnitPlacement(unit, target) };
            if (other.IsValid)
            {
                Put(other, before);
                moved.Add(new UnitPlacement(other, before));
            }
            return moved;
        }

        public void Remove(UnitSpawnId unit)
        {
            _occupants.Remove(GetCell(unit));
            _cells.Remove(unit);
        }

        private CellId GetCell(UnitSpawnId unit)
        {
            if (!_cells.TryGetValue(unit, out CellId cell))
            {
                throw new InvalidOperationException($"놓이지 않은 소환수다: {unit}");
            }
            return cell;
        }

        private void Put(UnitSpawnId unit, CellId cell)
        {
            _occupants[cell] = unit;
            _cells[unit] = cell;
        }
    }
}
