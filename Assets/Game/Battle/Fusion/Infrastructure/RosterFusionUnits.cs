using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Deployment.Infrastructure.Contracts;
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

        public RosterFusionUnits(SummonedUnitRoster roster)
        {
            _roster = roster;
        }

        public IReadOnlyList<FusionCandidate> GetCandidates()
        {
            IDeployment deployment = DeploymentCoordinator.Instance.Deployment;
            return _roster.SummonedUnits
                .Select(unit => new FusionCandidate(
                    unit.SpawnId, unit.Definition.Id, unit.Star, deployment.GetOrder(unit.SpawnId)))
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
            BubbleMessageSpawner.Instance.SpawnAtWorld("전투 중에는 합성이 불가능합니다", _roster.Get(unit).transform.position);
        }

        private static void NotifyFused(SummonedUnit unit, string message)
        {
            GlobalEventBus.Publish(new SummonedUnitFused(unit, unit.Star));
            BubbleMessageSpawner.Instance.SpawnAtWorld(message, unit.transform.position);
        }
    }
}
