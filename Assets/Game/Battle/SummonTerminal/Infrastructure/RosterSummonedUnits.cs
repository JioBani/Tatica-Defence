using System;
using System.Linq;
using Common.Data.Units.UnitLoadOuts;
using Scenes.Battle.Feature.Unit.Defenders;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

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
            return new PreparedSummon(_roster, _roster.CreateDefender(_getLoadout(unitDefinitionId), star));
        }

        public RefundableUnit FindRefundable(UnitSpawnId unitId)
        {
            Defender defender = Find(unitId);
            return defender != null
                ? new RefundableUnit(defender.Loadout.CreatePrices(), defender.Star, defender.Reinforcement)
                : null;
        }

        public Action Release(UnitSpawnId unitId)
        {
            Defender defender = Find(unitId);
            if (defender == null)
            {
                throw new InvalidOperationException($"보유하지 않은 소환수를 돌려보낼 수 없다: {unitId}");
            }
            return _roster.Release(defender);
        }

        private Defender Find(UnitSpawnId unitId)
        {
            return unitId.IsValid ? _roster.Defenders.FirstOrDefault(defender => defender.SpawnId.Equals(unitId)) : null;
        }

        private sealed class PreparedSummon : IPreparedSummon
        {
            private readonly SummonedUnitRoster _roster;
            private readonly Defender _defender;

            public PreparedSummon(SummonedUnitRoster roster, Defender defender)
            {
                _roster = roster;
                _defender = defender;
            }

            public Action Commit()
            {
                return _roster.AddToBench(_defender);
            }

            public void Discard()
            {
                _roster.Discard(_defender);
            }
        }
    }
}
