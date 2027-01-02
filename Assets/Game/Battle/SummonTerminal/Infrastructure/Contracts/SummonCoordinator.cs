using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Economy.Application.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Content.SummonTerminal;
using Tatica.Content.SummonTerminal.Infrastructure;
using Tatica.Content.Units.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.SummonTerminal.Infrastructure.Contracts
{
    /// <summary>
    /// 씬에 입력한 소환 터미널 설정을 제공하고, 씬 밖의 도구가 이 전장의 터미널과 경제를 찾는 곳.
    /// 거래 규칙과 순서는 Terminal이, 표시는 SummonTerminalView가 맡는다.
    /// </summary>
    public class SummonCoordinator : MonoBehaviour, ISummonLoadouts
    {
        [SerializeField] private DeploymentLimitAsset deploymentLimits;
        [SerializeField] private StarRateAsset starRates;

        private BattleLoadouts _loadouts;

        public ISummonTerminal Terminal { get; private set; }

        public IEconomy Economy { get; private set; }

        /// <summary>스캔에 나올 소환수를 이번 전장의 편성으로 정한다. 전장을 조립할 때 다른 메서드보다 먼저 한 번 부른다.</summary>
        public void SetLoadouts(BattleLoadouts loadouts)
        {
            _loadouts = loadouts ?? throw new ArgumentNullException(nameof(loadouts));
        }

        /// <summary>전장을 조립할 때 화면의 Awake보다 먼저 한 번 부른다.</summary>
        public void SetDependencies(ISummonTerminal terminal, IEconomy economy)
        {
            Terminal = terminal ?? throw new ArgumentNullException(nameof(terminal));
            Economy = economy ?? throw new ArgumentNullException(nameof(economy));
        }

        /// <summary>카드의 소환수 종류에 해당하는 출전 구성. 편성에 없는 종류면 예외를 던진다.</summary>
        public UnitLoadoutAsset GetLoadout(int unitDefinitionId)
        {
            return _loadouts.GetSummon(unitDefinitionId);
        }

        /// <summary>가격이 잘못된 출전 구성은 정의를 만들 때 에셋 이름과 함께 드러난다.</summary>
        public IReadOnlyList<SummonCandidate> CreateCandidates()
        {
            return _loadouts.Summons.Select(asset => asset.CreateDefinition())
                .Select(loadout => new SummonCandidate(loadout.Unit.Id, loadout.Unit.Cost, loadout.Prices))
                .ToArray();
        }

        public DeploymentLimitDefinition CreateDeploymentLimit()
        {
            return Require(deploymentLimits, "배치 상한표").CreateDefinition();
        }

        public StarRateTable CreateStarRates()
        {
            return Require(starRates, "성급 확률표").CreateTable();
        }

        private static T Require<T>(T asset, string label) where T : UnityEngine.Object
        {
            if (asset == null)
            {
                throw new InvalidOperationException($"[SummonCoordinator] {label}가 연결되지 않았습니다.");
            }
            return asset;
        }
    }
}
