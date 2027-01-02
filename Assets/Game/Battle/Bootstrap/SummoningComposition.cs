using Tatica.Battle.Deployment.Application;
using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Deployment.Infrastructure;
using Tatica.Battle.Deployment.Infrastructure.Contracts;
using Tatica.Battle.Economy.Application;
using Tatica.Battle.Economy.Application.Contracts;
using Tatica.Battle.Economy.Infrastructure.Contracts;
using Tatica.Battle.Fusion.Application;
using Tatica.Battle.Fusion.Infrastructure;
using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.SummonTerminal.Application;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Battle.SummonTerminal.Infrastructure;
using Tatica.Battle.SummonTerminal.Infrastructure.Contracts;
using Tatica.Battle.Synergies.Application;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>보유한 소환수를 바꾸는 경제, 소환 터미널, 합성, 배치와 시너지를 조립한다. 서로의 상태를 쓰므로 함께 만든다.</summary>
    internal sealed class SummoningComposition
    {
        private readonly SummonedUnitRoster _roster;
        private readonly SummonCoordinator _summons;
        private readonly DeploymentCoordinator _cells;
        private readonly BattleEconomy _economy;
        private readonly DeploymentFlow _deployment;

        public SummoningComposition(BattleSceneParts parts, BattleLoadouts loadouts, EventBus events)
        {
            _roster = parts.GetSingle<SummonedUnitRoster>();
            var messages = parts.GetSingle<BubbleMessageSpawner>();
            _summons = parts.GetSingle<SummonCoordinator>();
            _summons.SetLoadouts(loadouts);
            _cells = parts.GetSingle<DeploymentCoordinator>();
            Synergies = parts.GetSingle<SynergyCoordinator>();

            _economy = new BattleEconomy(parts.GetSingle<EconomyProvider>().CreateIncome());
            Terminal = new SummonTerminalFlow(
                _economy,
                new RosterSummonedUnits(_roster, _summons.GetLoadout),
                _summons.CreateCandidates(),
                _summons.CreateDeploymentLimit(),
                _summons.CreateStarRates(),
                new UnitySummonRandom());
            Fusion = new FusionFlow(new RosterFusionUnits(_roster, messages, events));
            _deployment = new DeploymentFlow(
                _cells.CreateCells(),
                new RosterDeployedUnits(_roster, _cells.GetPosition, events),
                new DeploymentConditions(parts.GetSingle<RoundCoordinator>(), Terminal),
                Fusion);

            _roster.SetDependencies(_deployment, events);
            _cells.SetDependencies(_deployment);
            _summons.SetDependencies(Terminal, _economy);
            Synergies.SetDependencies(
                new SynergyFactory(),
                new SummonTraitDraw(count => UnityEngine.Random.Range(0, count)),
                parts.GetSingle<UnitGenerator>().SpawnedUnits,
                _roster,
                messages,
                events);
            events.Subscribe<SummonedUnitRosterChanged>(HandleRosterChanged);
        }

        public SummonTerminalFlow Terminal { get; }

        public FusionFlow Fusion { get; }

        public SynergyCoordinator Synergies { get; }

        public void Provide(DependencyConnections connections)
        {
            connections.Provide<IEconomy>(_economy);
            connections.Provide<ISummonTerminalStatus>(Terminal);
            connections.Provide<ISummonOffers>(Terminal);
            connections.Provide<ISummonTerminal>(Terminal);
            connections.Provide<ISummonLoadouts>(_summons);
            connections.Provide<ISummonedUnitList>(_roster);
            connections.Provide<IDeploymentStatus>(_deployment);
            connections.Provide<IDeployment>(_deployment);
            connections.Provide<IDeploymentCells>(_cells);
            connections.Provide<ISynergyOverview>(Synergies);
        }

        private void HandleRosterChanged(SummonedUnitRosterChanged change)
        {
            if (change.Change == SummonedUnitChanges.Spawn)
            {
                SummonedUnitSequence.Run(new SummonedUnitSteps(Synergies, Fusion, change.SummonedUnit));
            }
        }
    }
}
