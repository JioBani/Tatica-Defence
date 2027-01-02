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
        private DeploymentCoordinator _coordinator;
        private BubbleMessageSpawner _messages;

        /// <summary>전장을 조립할 때 첫 입력보다 먼저 한 번 부른다.</summary>
        public void SetDependencies(DeploymentCoordinator coordinator, BubbleMessageSpawner messages)
        {
            _coordinator = coordinator;
            _messages = messages;
        }

        /// <summary>정비가 아닐 때 놓으면 보여줄 안내.</summary>
        protected abstract string NotInMaintenanceMessage { get; }

        protected override bool Accept(Draggable2D item)
        {
            bool isPlaced = false;
            if (item.TryGetComponent(out SummonedUnit unit))
            {
                isPlaced = _coordinator.Deployment.TryPlace(
                    unit.SpawnId, _coordinator.GetCellId(transform), out DeploymentFailure failure);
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
