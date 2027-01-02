using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Deployment.Infrastructure.Contracts;
using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Deployment.Presentation
{
    /// <summary>끌어온 소환수를 배치에 넘기고, 거절되면 이유를 보여주는 칸.</summary>
    public abstract class UnitCell : DropZone2D,
        IDependencyReceiver<IDeployment>, IDependencyReceiver<IDeploymentCells>, IDependencyReceiver<BubbleMessageSpawner>
    {
        private IDeployment _deployment;
        private IDeploymentCells _cells;
        private BubbleMessageSpawner _messages;

        public void SetDependency(IDeployment deployment)
        {
            _deployment = deployment;
        }

        public void SetDependency(IDeploymentCells cells)
        {
            _cells = cells;
        }

        public void SetDependency(BubbleMessageSpawner messages)
        {
            _messages = messages;
        }

        /// <summary>정비가 아닐 때 놓으면 보여줄 안내.</summary>
        protected abstract string NotInMaintenanceMessage { get; }

        protected override bool Accept(Draggable2D item)
        {
            bool isPlaced = false;
            if (item.TryGetComponent(out SummonedUnit unit))
            {
                isPlaced = _deployment.TryPlace(unit.SpawnId, _cells.GetCellId(transform), out DeploymentFailure failure);
                if (!isPlaced)
                {
                    ShowFailure(failure, item);
                }
            }
            else
            {
                Debug.LogWarning($"[UnitCell] 소환수가 아닌 '{item.name}'은 '{name}'에 놓을 수 없다.");
            }
            return isPlaced;
        }

        private void ShowFailure(DeploymentFailure failure, Draggable2D item)
        {
            switch (failure)
            {
                case DeploymentFailure.NotInMaintenance:
                    _messages.SpawnAtWorld(NotInMaintenanceMessage, item.transform.position);
                    break;
                case DeploymentFailure.LimitReached:
                    _messages.SpawnAtWorld("배치 한계 초과!", item.transform.position);
                    break;
                case DeploymentFailure.SameCell:
                    // 들었다가 제자리에 놓은 것이므로 안내하지 않는다.
                    break;
                default:
                    Debug.LogWarning($"[UnitCell] '{item.name}'을 '{name}'에 놓지 못했다: {failure}.");
                    break;
            }
        }
    }
}
