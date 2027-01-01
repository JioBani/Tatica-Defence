using System;
using System.Collections.Generic;
using System.Linq;
using Common.Scripts.SceneSingleton;
using Common.Scripts.TransformChildrenIterator;
using Scenes.Battle.Feature.Rounds;
using Scenes.Battle.Feature.Unit.SummonedUnits;
using Tatica.Battle.Deployment.Application;
using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Fusion.Infrastructure.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.SummonTerminal.Infrastructure.Contracts;
using UnityEngine;

namespace Tatica.Battle.Deployment.Infrastructure.Contracts
{
    /// <summary>씬에서 배치를 찾는 곳. 대기석과 전장 칸에 번호와 위치 순서를 매긴다. 배치 규칙과 순서는 Deployment가 맡는다.</summary>
    public class DeploymentCoordinator : SceneSingleton<DeploymentCoordinator>, IDeploymentConditions
    {
        [SerializeField] private SummonedUnitRoster summonedUnitRoster;

        /// <summary>자식 순서가 대기석 번호이자 새 소환수를 놓는 순서다.</summary>
        [SerializeField] private GameObject benchParent;
        [SerializeField] private GameObject battlefieldParent;

        private Dictionary<Transform, CellId> _cellIds;
        private DeploymentFlow _flow;

        /// <summary>다른 컴포넌트의 Awake 순서와 관계없이 쓸 수 있도록 처음 읽을 때 만든다.</summary>
        public IDeployment Deployment => _flow ??= CreateFlow();

        bool IDeploymentConditions.IsMaintenance => RoundCoordinator.Instance.CurrentState == RoundPhase.Maintenance;

        int IDeploymentConditions.DeploymentLimit => SummonCoordinator.Instance.Terminal.DeploymentLimit;

        /// <summary>씬의 칸에 매긴 번호. 배치에 쓰는 칸이 아니면 예외를 던진다.</summary>
        public CellId GetCellId(Transform cell)
        {
            _ = Deployment;
            if (!_cellIds.TryGetValue(cell, out CellId id))
            {
                throw new InvalidOperationException($"[DeploymentCoordinator] '{cell.name}'은 대기석이나 전장의 칸이 아니다.");
            }
            return id;
        }

        protected override void OnAwakeSingleton()
        {
            base.OnAwakeSingleton();

            // 잘못된 연결은 첫 배치까지 미루지 않고 전장을 시작할 때 드러낸다.
            _ = Deployment;
        }

        private DeploymentFlow CreateFlow()
        {
            if (summonedUnitRoster == null || benchParent == null || battlefieldParent == null)
            {
                throw new InvalidOperationException("[DeploymentCoordinator] 보유 목록, 대기석과 전장 칸의 부모를 모두 연결해야 합니다.");
            }

            var cells = new Dictionary<CellId, Transform>();
            AddCells(cells, Placement.Bench, benchParent.transform);
            AddCells(cells, Placement.Battlefield, battlefieldParent.transform);

            // 부모 위치를 더한 좌표는 같은 줄에서도 끝자리가 다를 수 있어, 소수 둘째 자리까지 같으면 같은 높이로 본다.
            IEnumerable<CellId> ordered = cells
                .OrderByDescending(pair => Mathf.Round(pair.Value.position.y * 100f))
                .ThenBy(pair => pair.Value.position.x)
                .Select(pair => pair.Key);
            var flow = new DeploymentFlow(
                ordered,
                new RosterDeployedUnits(summonedUnitRoster, cell => cells[cell].position),
                this,
                FusionCoordinator.Instance.Fusion);
            _cellIds = cells.ToDictionary(pair => pair.Value, pair => pair.Key);
            return flow;
        }

        private static void AddCells(Dictionary<CellId, Transform> cells, Placement placement, Transform parent)
        {
            int index = 0;
            foreach (Transform cell in parent.ChildrenForward())
            {
                cells.Add(new CellId(placement, index), cell);
                index++;
            }
        }
    }
}
