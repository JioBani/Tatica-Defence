using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Fusion.Application.Contracts;
using Tatica.Battle.Fusion.Domain.Contracts;
using Tatica.Battle.Fusion.Infrastructure.Contracts;
using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared;

namespace Tatica.Battle.Fusion.Infrastructure
{
    /// <summary>합성 결과를 씬의 보유 목록과 소환수에 반영한다.</summary>
    public sealed class RosterFusionUnits : IFusionUnits
    {
        private readonly SummonedUnitRoster _roster;
        private readonly BubbleMessageSpawner _messages;
        private readonly EventBus _events;

        public RosterFusionUnits(SummonedUnitRoster roster, BubbleMessageSpawner messages, EventBus events)
        {
            _roster = roster;
            _messages = messages;
            _events = events;
        }

        public IReadOnlyList<FusionCandidate> GetCandidates()
        {
            return _roster.SummonedUnits
                .Select(unit => new FusionCandidate(unit.SpawnId, unit.Definition.Id, unit.Star, _roster.GetOrder(unit)))
                .ToArray();
        }

        public Action Release(UnitSpawnId unit)
        {
            return _roster.Release(_roster.Get(unit));
        }

        public Action UpgradeStar(UnitSpawnId unit)
        {
            SummonedUnit survivor = _roster.Get(unit);
            survivor.UpgradeStar();
            return () => NotifyFused(survivor, $"★{survivor.Star} 승급!");
        }

        public Action Reinforce(UnitSpawnId unit, int amount)
        {
            SummonedUnit target = _roster.Get(unit);
            target.Reinforce(amount);
            return () => NotifyFused(target, $"★{target.Star}+{target.Reinforcement}강 강화!");
        }

        public void NotifyBlocked(UnitSpawnId unit)
        {
            _messages.SpawnAtWorld("전투 중에는 합성이 불가능합니다", _roster.Get(unit).transform.position);
        }

        private void NotifyFused(SummonedUnit unit, string message)
        {
            _events.Publish(new SummonedUnitFused(unit, unit.Star));
            _messages.SpawnAtWorld(message, unit.transform.position);
        }
    }
}
