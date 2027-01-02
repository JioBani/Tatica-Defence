using System;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Units.Infrastructure;

namespace Tatica.Battle.SummonTerminal.Infrastructure
{
    /// <summary>터미널의 소환과 환원을 씬의 보유 목록에 반영한다.</summary>
    public sealed class RosterSummonedUnits : ISummonedUnits
    {
        private readonly SummonedUnitRoster _roster;
        private readonly Func<int, UnitLoadoutAsset> _getLoadout;

        public RosterSummonedUnits(SummonedUnitRoster roster, Func<int, UnitLoadoutAsset> getLoadout)
        {
            _roster = roster;
            _getLoadout = getLoadout;
        }

        public bool HasBenchSpace => _roster.HasBenchSpace;

        public IPreparedSummon Prepare(int unitDefinitionId, int star)
        {
            return new PreparedSummon(_roster, _roster.CreateSummonedUnit(_getLoadout(unitDefinitionId), star));
        }

        public RefundableUnit FindRefundable(UnitSpawnId unitId)
        {
            SummonedUnit unit = _roster.Find(unitId);
            return unit != null
                ? new RefundableUnit(unit.Loadout.CreatePrices(), unit.Star, unit.Reinforcement)
                : null;
        }

        public Action Release(UnitSpawnId unitId)
        {
            return _roster.Release(_roster.Get(unitId));
        }

        private sealed class PreparedSummon : IPreparedSummon
        {
            private readonly SummonedUnitRoster _roster;
            private readonly SummonedUnit _unit;

            public PreparedSummon(SummonedUnitRoster roster, SummonedUnit unit)
            {
                _roster = roster;
                _unit = unit;
            }

            public Action Commit()
            {
                return _roster.AddToBench(_unit);
            }

            public void Discard()
            {
                _roster.Discard(_unit);
            }
        }
    }
}
