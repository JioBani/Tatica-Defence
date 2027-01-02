using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Deployment.Infrastructure.Contracts;
using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Deployment.Presentation
{
    /// <summary>끌어온 소환수를 배치에 넘기고, 거절되면 이유를 보여주는 칸.</summary>
    public abstract class UnitCell : DropZone2D
    {
        /// <summary>정비가 아닐 때 놓으면 보여줄 안내.</summary>
        protected abstract string NotInMaintenanceMessage { get; }

        protected override bool Accept(Draggable2D item)
        {
            bool isPlaced = false;
            if (item.TryGetComponent(out SummonedUnit unit))
            {
                DeploymentCoordinator coordinator = DeploymentCoordinator.Instance;
                isPlaced = coordinator.Deployment.TryPlace(
                    unit.SpawnId, coordinator.GetCellId(transform), out DeploymentFailure failure);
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
                    BubbleMessageSpawner.Instance.SpawnAtWorld(NotInMaintenanceMessage, item.transform.position);
                    break;
                case DeploymentFailure.LimitReached:
                    BubbleMessageSpawner.Instance.SpawnAtWorld("배치 한계 초과!", item.transform.position);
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
