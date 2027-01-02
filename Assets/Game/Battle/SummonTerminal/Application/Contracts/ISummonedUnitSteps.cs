namespace Tatica.Battle.SummonTerminal.Application.Contracts
{
    /// <summary>새로 보유한 소환수 하나에 이어지는 일. 부르는 순서는 SummonedUnitSequence가 정한다.</summary>
    public interface ISummonedUnitSteps
    {
        /// <summary>소환술사 효과와 특성을 배정한다.</summary>
        void AssignSynergies();

        /// <summary>이 소환수로 가능해진 합성을 처리한다. 전투 중이면 합성할 수 없다고 알린다.</summary>
        void Fuse();
    }
}
