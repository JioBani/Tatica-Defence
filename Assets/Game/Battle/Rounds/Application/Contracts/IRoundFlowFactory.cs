namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>한 전장의 라운드 진행을 만든다. 씬 연결부가 구현 타입을 알지 않게 한다.</summary>
    public interface IRoundFlowFactory
    {
        IRoundControl Create(IRoundHost host);
    }
}
