namespace Tatica.Battle.Deployment.Presentation
{
    /// <summary>전장에 나가지 않은 소환수 하나를 두는 대기석.</summary>
    public class BenchSlot : UnitCell
    {
        protected override string NotInMaintenanceMessage => "전투 중에는 이동할 수 없습니다!";
    }
}
