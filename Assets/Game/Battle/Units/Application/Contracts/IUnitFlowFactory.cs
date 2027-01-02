namespace Tatica.Battle.Units.Application.Contracts
{
    /// <summary>유닛 하나가 쓸 능력치와 행동 상태를 만든다. 씬 연결부가 구현 타입을 알지 않게 한다.</summary>
    public interface IUnitFlowFactory
    {
        IUnitStatSheet CreateStatSheet();

        /// <param name="canMove">공격 대상이 없을 때 이동하는 유닛인지 여부.</param>
        IUnitActionFlow CreateActionFlow(IUnitActionHost host, bool canMove);
    }
}
