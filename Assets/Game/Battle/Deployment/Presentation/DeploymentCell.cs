using Common.Scripts.InspectorDescriptionAttributes;

namespace Tatica.Battle.Deployment.Presentation
{
    /// <summary>소환수 하나를 놓는 전장 칸.</summary>
    [InspectorDescription("정비 페이즈에서만 소환수를 놓을 수 있는 전장 배치 칸", InspectorMessageType.Info)]
    public class DeploymentCell : UnitCell
    {
        protected override string NotInMaintenanceMessage => "전투 중에는 배치할 수 없습니다!";
    }
}
