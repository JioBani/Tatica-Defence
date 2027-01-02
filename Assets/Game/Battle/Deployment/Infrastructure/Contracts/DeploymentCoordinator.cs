using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Deployment.Infrastructure.Contracts
{
    /// <summary>씬에서 배치를 찾는 곳. 대기석과 전장 칸에 번호와 위치 순서를 매긴다. 배치 규칙과 순서는 Deployment가 맡는다.</summary>
    public class DeploymentCoordinator : MonoBehaviour
    {
        /// <summary>자식 순서가 대기석 번호이자 새 소환수를 놓는 순서다.</summary>
        [SerializeField] private GameObject benchParent;
        [SerializeField] private GameObject battlefieldParent;

        private Dictionary<CellId, Transform> _cells;
        private Dictionary<Transform, CellId> _cellIds;

        public IDeployment Deployment { get; private set; }

        /// <summary>전장을 조립할 때 화면의 Awake보다 먼저 한 번 부른다.</summary>
        public void SetDependencies(IDeployment deployment)
        {
            Deployment = deployment ?? throw new ArgumentNullException(nameof(deployment));
        }

        /// <summary>씬의 칸에 번호를 매기고 위에서 아래로, 같은 높이에서는 왼쪽부터 늘어놓는다.</summary>
        public IReadOnlyList<CellId> CreateCells()
        {
            if (benchParent == null || battlefieldParent == null)
            {
                throw new InvalidOperationException("[DeploymentCoordinator] 대기석과 전장 칸의 부모를 모두 연결해야 합니다.");
            }

            _cells = new Dictionary<CellId, Transform>();
            AddCells(Placement.Bench, benchParent.transform);
            AddCells(Placement.Battlefield, battlefieldParent.transform);
            _cellIds = _cells.ToDictionary(pair => pair.Value, pair => pair.Key);

            // 부모 위치를 더한 좌표는 같은 줄에서도 끝자리가 다를 수 있어, 소수 둘째 자리까지 같으면 같은 높이로 본다.
            return _cells
                .OrderByDescending(pair => Mathf.Round(pair.Value.position.y * 100f))
                .ThenBy(pair => pair.Value.position.x)
                .Select(pair => pair.Key)
                .ToArray();
        }

        public Vector3 GetPosition(CellId cell)
        {
            return _cells[cell].position;
        }

        /// <summary>씬의 칸에 매긴 번호. 배치에 쓰는 칸이 아니면 예외를 던진다.</summary>
        public CellId GetCellId(Transform cell)
        {
            if (!_cellIds.TryGetValue(cell, out CellId id))
            {
                throw new InvalidOperationException($"[DeploymentCoordinator] '{cell.name}'은 대기석이나 전장의 칸이 아니다.");
            }
            return id;
        }

        private void AddCells(Placement placement, Transform parent)
        {
            int index = 0;
            foreach (Transform cell in parent.ChildrenForward())
            {
                _cells.Add(new CellId(placement, index), cell);
                index++;
            }
        }
    }
}
