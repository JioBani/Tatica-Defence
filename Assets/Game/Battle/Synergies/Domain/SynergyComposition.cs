using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Synergies;

namespace Tatica.Battle.Synergies.Domain
{
    /// <summary>
    /// 시너지를 셀 때 쓰는 전장 구성. 소환수는 꺼낸 건마다 구분하고, 수는 서로 다른 소환수 종류로 센다.
    /// 전투 중에는 시작할 때의 구성을 쓰고, 그동안의 배치 변화는 전투가 끝난 뒤 반영한다.
    /// </summary>
    public sealed class SynergyComposition
    {
        private readonly Dictionary<UnitSpawnId, DeployedUnit> _deployed = new Dictionary<UnitSpawnId, DeployedUnit>();

        /// <summary>전투를 시작할 때의 구성. 전투 중이 아니면 null이다.</summary>
        private Dictionary<UnitSpawnId, DeployedUnit> _combatStart;

        public IReadOnlyCollection<UnitSpawnId> Units => Current.Keys;

        private Dictionary<UnitSpawnId, DeployedUnit> Current => _combatStart ?? _deployed;

        /// <summary>전장에 놓인 소환수를 기록한다. 이미 있는 소환수를 다시 놓아도 한 기다.</summary>
        /// <param name="unitId">소환수 종류. 같은 종류는 몇 기를 놓아도 하나로 센다.</param>
        public void Deploy(UnitSpawnId unit, int unitId, IEnumerable<SynergyDefinition> synergies)
        {
            if (!unit.IsValid)
            {
                throw new ArgumentException($"꺼내지 않은 소환수(종류 {unitId})는 배치할 수 없다.", nameof(unit));
            }

            _deployed[unit] = new DeployedUnit(unitId, synergies);
        }

        /// <summary>전장을 떠난 소환수를 지운다. 놓여 있지 않았으면 아무것도 바뀌지 않는다.</summary>
        public void Withdraw(UnitSpawnId unit)
        {
            _deployed.Remove(unit);
        }

        public void HoldForCombat()
        {
            _combatStart = new Dictionary<UnitSpawnId, DeployedUnit>(_deployed);
        }

        public void ReleaseAfterCombat()
        {
            _combatStart = null;
        }

        public bool HasSynergy(UnitSpawnId unit, SynergyDefinition synergy)
        {
            return Current.TryGetValue(unit, out DeployedUnit deployed) && deployed.Synergies.Contains(synergy);
        }

        /// <summary>시너지를 가진 서로 다른 소환수 종류의 수.</summary>
        public int CountUnitTypes(SynergyDefinition synergy)
        {
            return Current.Values
                .Where(unit => unit.Synergies.Contains(synergy))
                .Select(unit => unit.UnitId)
                .Distinct()
                .Count();
        }

        private sealed class DeployedUnit
        {
            public DeployedUnit(int unitId, IEnumerable<SynergyDefinition> synergies)
            {
                UnitId = unitId;
                Synergies = new HashSet<SynergyDefinition>(synergies);
            }

            public int UnitId { get; }

            public HashSet<SynergyDefinition> Synergies { get; }
        }
    }
}
