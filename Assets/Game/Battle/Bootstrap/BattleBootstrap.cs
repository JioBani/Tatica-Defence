using Tatica.Battle.CameraControl.Presentation;
using Tatica.Battle.Combat.Application;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Infrastructure;
using Tatica.Battle.Deployment.Application;
using Tatica.Battle.Deployment.Infrastructure;
using Tatica.Battle.Deployment.Infrastructure.Contracts;
using Tatica.Battle.Deployment.Presentation;
using Tatica.Battle.Economy.Application;
using Tatica.Battle.Economy.Infrastructure.Contracts;
using Tatica.Battle.Effects.Application;
using Tatica.Battle.Fusion.Application;
using Tatica.Battle.Fusion.Infrastructure;
using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.Rounds.Application;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Rounds.Presentation;
using Tatica.Battle.Settlement.Presentation;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Battle.SummonTerminal.Application;
using Tatica.Battle.SummonTerminal.Infrastructure;
using Tatica.Battle.SummonTerminal.Infrastructure.Contracts;
using Tatica.Battle.SummonTerminal.Presentation;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Battle.Synergies.Presentation;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Battle.Units.Presentation.Stats;
using Tatica.Battle.Waves.Infrastructure;
using Tatica.Battle.Waves.Presentation;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>
    /// 전장 씬을 조립하고 시작한다. 씬의 다른 컴포넌트보다 먼저 실행되어 각 기능의 구현을 만들고 필요한 곳에 넘긴다.
    /// 만든 객체와 구독은 모두 이 씬에 속하므로 씬을 다시 열면 처음부터 새로 만든다.
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    [DisallowMultipleComponent]
    public sealed class BattleBootstrap : MonoBehaviour
    {
        private BattleSceneParts _parts;
        private EventBus _events;
        private RoundCoordinator _rounds;
        private ObjectPooler _pooler;
        private BubbleMessageSpawner _messages;
        private UnitGenerator _unitGenerator;
        private SummonedUnitRoster _roster;
        private SummonCoordinator _summonCoordinator;
        private DeploymentCoordinator _deploymentCoordinator;
        private SynergyCoordinator _synergyCoordinator;

        private SummonTerminalFlow _terminal;
        private DeploymentFlow _deployment;
        private FusionFlow _fusion;

        private void Awake()
        {
            try
            {
                Assemble();
            }
            catch
            {
                _parts?.Deactivate();
                throw;
            }
        }

        /// <summary>다른 컴포넌트의 Awake가 모두 끝난 뒤, 화면의 Start보다 먼저 전장을 시작한다.</summary>
        private void Start()
        {
            try
            {
                var summoners = _parts.GetSingle<SummonerRoster>();
                summoners.SpawnSummoners();
                _synergyCoordinator.PrepareSynergies(summoners.Formation, summoners.Summoners);
                _rounds.StartRound();
            }
            catch
            {
                _parts.Deactivate();
                throw;
            }
        }

        private void Assemble()
        {
            _parts = new BattleSceneParts(gameObject.scene);
            _events = new EventBus();
            _rounds = _parts.GetSingle<RoundCoordinator>();
            _pooler = _parts.GetSingle<ObjectPooler>();
            _messages = _parts.GetSingle<BubbleMessageSpawner>();
            _unitGenerator = _parts.GetSingle<UnitGenerator>();
            _roster = _parts.GetSingle<SummonedUnitRoster>();
            _summonCoordinator = _parts.GetSingle<SummonCoordinator>();
            _deploymentCoordinator = _parts.GetSingle<DeploymentCoordinator>();
            _synergyCoordinator = _parts.GetSingle<SynergyCoordinator>();

            _messages.SetDependencies(_pooler);

            ISkillFactory skills = new SkillRegistry(BattleSkills.Registrations);
            ConnectPooledObjects(skills);
            ConnectSummoning(skills);
            ConnectCombat();
            ConnectViews();
        }

        /// <summary>풀에서 새로 만드는 유닛과 투사체가 쓸 구현을 정한다.</summary>
        private void ConnectPooledObjects(ISkillFactory skills)
        {
            ICombatResolver combat = new CombatResolver();
            var projectiles = _parts.GetSingle<ProjectileGenerator>();
            projectiles.SetDependencies(combat);

            var connection = new PooledObjectConnection(
                _rounds, _parts.GetSingle<TimerScheduler>(), skills, _messages,
                new EffectReactionQueue(() => _rounds.CurrentBattle), projectiles, combat, _events);
            _pooler.SetConnection(connection.Connect);
        }

        /// <summary>소환, 배치와 합성은 서로의 상태를 쓰므로 함께 만든다.</summary>
        private void ConnectSummoning(ISkillFactory skills)
        {
            _unitGenerator.SetDependencies(skills);
            _roster.ValidateSkills(_summonCoordinator.AppearUnits);

            var economy = new BattleEconomy(_parts.GetSingle<EconomyProvider>().CreateIncome());
            _terminal = new SummonTerminalFlow(
                economy,
                new RosterSummonedUnits(_roster, _summonCoordinator.GetLoadout),
                _summonCoordinator.CreateCandidates(),
                _summonCoordinator.CreateDeploymentLimit(),
                _summonCoordinator.CreateStarRates(),
                new UnitySummonRandom());
            _fusion = new FusionFlow(new RosterFusionUnits(_roster, _messages, _events));
            _deployment = new DeploymentFlow(
                _deploymentCoordinator.CreateCells(),
                new RosterDeployedUnits(_roster, _deploymentCoordinator.GetPosition, _events),
                new DeploymentConditions(_rounds, _terminal),
                _fusion);

            _roster.SetDependencies(_deployment, _events);
            _deploymentCoordinator.SetDependencies(_deployment);
            _summonCoordinator.SetDependencies(_terminal, economy);
        }

        private void ConnectCombat()
        {
            _synergyCoordinator.SetDependencies(
                new SynergyFactory(), _unitGenerator.SpawnedUnits, _roster, _messages, _events);

            var waves = _parts.GetSingle<WaveSpawner>();
            waves.SetDependencies(_rounds, _events);

            var steps = new BattlePhaseSteps(_terminal, _fusion, _synergyCoordinator, waves);
            _rounds.SetDependencies(new RoundFlow(_rounds, steps), _events, _parts.GetSingle<IBattleExit>());
            _events.Subscribe<SummonedUnitRosterChanged>(HandleRosterChanged);
        }

        /// <summary>합성하면 재료가 사라지므로 시너지를 배정한 뒤에 합성을 시작한다.</summary>
        private void HandleRosterChanged(SummonedUnitRosterChanged change)
        {
            if (change.Change == SummonedUnitChanges.Spawn)
            {
                _synergyCoordinator.AssignSynergies(change.SummonedUnit);
                _fusion.HandleSummoned(change.SummonedUnit.SpawnId);
            }
        }

        private void ConnectViews()
        {
            ConnectRoundViews();
            ConnectSummonViews();

            foreach (UnitCell cell in _parts.GetAll<UnitCell>())
            {
                cell.SetDependencies(_deploymentCoordinator, _messages);
            }
            foreach (StatInfoPanel view in _parts.GetAll<StatInfoPanel>())
            {
                view.SetDependencies(_events);
            }
            foreach (SynergyListPanel view in _parts.GetAll<SynergyListPanel>())
            {
                view.SetDependencies(_synergyCoordinator, _events);
            }
            foreach (SynergyDetailPanel view in _parts.GetAll<SynergyDetailPanel>())
            {
                view.SetDependencies(_synergyCoordinator, _events);
            }
        }

        private void ConnectRoundViews()
        {
            foreach (BattleCameraController view in _parts.GetAll<BattleCameraController>())
            {
                view.SetDependencies(_rounds);
            }
            foreach (BattlePerspectiveView view in _parts.GetAll<BattlePerspectiveView>())
            {
                view.SetDependencies(_rounds);
            }
            foreach (RoundCounterView view in _parts.GetAll<RoundCounterView>())
            {
                view.SetDependencies(_rounds);
            }
            foreach (RoundFailCountView view in _parts.GetAll<RoundFailCountView>())
            {
                view.SetDependencies(_rounds);
            }
            foreach (ClearAndExitView view in _parts.GetAll<ClearAndExitView>())
            {
                view.SetDependencies(_rounds);
            }
            foreach (NextWaveView view in _parts.GetAll<NextWaveView>())
            {
                view.SetDependencies(_rounds);
            }
            foreach (RemainingInvaderCountView view in _parts.GetAll<RemainingInvaderCountView>())
            {
                view.SetDependencies(_rounds);
            }
        }

        private void ConnectSummonViews()
        {
            foreach (SummonTerminalView view in _parts.GetAll<SummonTerminalView>())
            {
                view.SetDependencies(_messages, _events);
            }
            foreach (SummonOfferView view in _parts.GetAll<SummonOfferView>())
            {
                view.SetDependencies(_summonCoordinator, _messages);
            }
            foreach (RefundDropZone view in _parts.GetAll<RefundDropZone>())
            {
                view.SetDependencies(_terminal, _messages);
            }
            foreach (StarRatesPanel view in _parts.GetAll<StarRatesPanel>())
            {
                view.SetDependencies(_terminal);
            }
            foreach (DeploymentLimitText view in _parts.GetAll<DeploymentLimitText>())
            {
                view.SetDependencies(_deployment, _terminal, _rounds, _events);
            }
        }
    }
}
