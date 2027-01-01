using System;
using System.Collections.Generic;
using System.Linq;
using Common.Data.Units.UnitLoadOuts;
using Common.Scripts.SceneSingleton;
using Common.Scripts.StateBase;
using Scenes.Battle.Feature.Rounds;
using Scenes.Battle.Feature.Unit.Defenders;
using Tatica.Battle.Economy.Application.Contracts;
using Tatica.Battle.Economy.Infrastructure.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.SummonTerminal.Application;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Content.SummonTerminal;
using Tatica.Content.SummonTerminal.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.SummonTerminal.Infrastructure.Contracts
{
    /// <summary>
    /// 씬에서 소환 터미널을 찾는 곳. 씬에 입력한 설정으로 터미널을 만들고 정비의 시작과 끝을 전달한다.
    /// 거래 규칙과 순서는 Terminal이, 표시는 SummonTerminalView가 맡는다.
    /// </summary>
    public class SummonCoordinator : SceneSingleton<SummonCoordinator>, IStateListener<RoundPhase>
    {
        [SerializeField] private EconomyProvider economyProvider;
        [SerializeField] private SummonedUnitRoster summonedUnitRoster;
        [SerializeField] private List<UnitLoadoutAsset> appearUnits;
        [SerializeField] private DeploymentLimitAsset deploymentLimits;
        [SerializeField] private StarRateAsset starRates;

        private SummonTerminalFlow _flow;
        private Dictionary<int, UnitLoadoutAsset> _loadouts;

        /// <summary>다른 컴포넌트의 Awake 순서와 관계없이 쓸 수 있도록 처음 읽을 때 만든다.</summary>
        public ISummonTerminal Terminal => Flow;

        public IEconomy Economy => economyProvider.Ledger;

        private SummonTerminalFlow Flow => _flow ??= CreateFlow();

        /// <summary>카드의 소환수 종류에 해당하는 출전 구성. 스캔 목록에 없는 종류면 예외를 던진다.</summary>
        public UnitLoadoutAsset GetLoadout(int unitDefinitionId)
        {
            return _loadouts[unitDefinitionId];
        }

        /// <summary>전장에 소환수를 더 놓을 수 없으면 true.</summary>
        public bool IsDeploymentLimitReached()
        {
            return summonedUnitRoster.GetPlacementCount(Placement.BattleArea) >= Terminal.DeploymentLimit;
        }

        protected override void OnAwakeSingleton()
        {
            base.OnAwakeSingleton();

            // 잘못된 설정과 스킬은 첫 소환까지 미루지 않고 전장을 시작할 때 드러낸다.
            summonedUnitRoster.ValidateSkills(appearUnits);
            _ = Flow;
        }

        private void OnEnable()
        {
            RoundCoordinator.Instance.RegisterListener(this);
        }

        private void OnDisable()
        {
            // 씬 언로드(재도전 재로드 등) 시 RoundCoordinator가 먼저 파괴될 수 있어 존재를 확인한다.
            if (RoundCoordinator.Instance != null)
            {
                RoundCoordinator.Instance.UnregisterListener(this);
            }
        }

        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Maintenance)
            {
                Flow.BeginMaintenance(RoundCoordinator.Instance.RoundNumber);
            }
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType) { }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Maintenance)
            {
                Flow.EndMaintenance();
            }
        }

        private SummonTerminalFlow CreateFlow()
        {
            if (economyProvider == null || deploymentLimits == null || starRates == null)
            {
                throw new InvalidOperationException("[SummonCoordinator] 경제, 배치 상한표, 성급 확률표를 모두 연결해야 합니다.");
            }

            _loadouts = CreateLoadouts();
            return new SummonTerminalFlow(
                economyProvider.Ledger,
                new RosterSummonedUnits(summonedUnitRoster, GetLoadout),
                appearUnits.Select(loadout => new SummonCandidate(loadout.Unit.ID, loadout.Unit.Cost, loadout.CreatePrices())),
                deploymentLimits.CreateDefinition(),
                starRates.CreateTable(),
                new UnitySummonRandom());
        }

        private Dictionary<int, UnitLoadoutAsset> CreateLoadouts()
        {
            var loadouts = new Dictionary<int, UnitLoadoutAsset>();
            foreach (UnitLoadoutAsset loadout in appearUnits)
            {
                if (!loadouts.TryAdd(loadout.Unit.ID, loadout))
                {
                    throw new InvalidOperationException($"[SummonCoordinator] 스캔 목록에 소환수 {loadout.Unit.ID}이 두 번 있습니다.");
                }
            }
            return loadouts;
        }
    }
}
