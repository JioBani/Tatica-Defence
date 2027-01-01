using System.Collections.Generic;
using Scenes.Battle.Feature.Units;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Battle.Units.Infrastructure.Contracts
{
    /// <summary>한 전장에서 꺼낸 유닛을 생성 번호로 찾는다. 순수 코드가 번호로 가리킨 유닛을 씬 객체로 바꿀 때 쓴다.</summary>
    public sealed class SpawnedUnits
    {
        private readonly Dictionary<UnitSpawnId, Unit> _units = new();
        private readonly Dictionary<Unit, UnitSpawnId> _lastIds = new();

        /// <summary>유닛을 꺼낼 때마다 부른다. 재사용한 객체의 이전 번호는 지우므로 풀의 크기만큼만 쌓인다.</summary>
        public void Add(UnitSpawnId id, Unit unit)
        {
            if (_lastIds.TryGetValue(unit, out UnitSpawnId previous))
            {
                _units.Remove(previous);
            }
            _lastIds[unit] = id;
            _units.Add(id, unit);
        }

        /// <summary>풀로 돌아갔거나 다른 번호로 다시 나온 유닛이면 null이다.</summary>
        public Unit Find(UnitSpawnId id)
        {
            bool isSpawned = _units.TryGetValue(id, out Unit unit) && unit != null && unit.SpawnId.Equals(id);
            return isSpawned ? unit : null;
        }
    }
}
