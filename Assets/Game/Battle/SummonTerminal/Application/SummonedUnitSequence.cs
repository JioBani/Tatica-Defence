using Tatica.Battle.SummonTerminal.Application.Contracts;

namespace Tatica.Battle.SummonTerminal.Application
{
    /// <summary>소환수를 새로 보유했을 때 기능들이 움직이는 순서.</summary>
    public static class SummonedUnitSequence
    {
        /// <summary>합성하면 재료가 사라지므로 시너지를 배정한 뒤에 합성한다.</summary>
        public static void Run(ISummonedUnitSteps steps)
        {
            steps.AssignSynergies();
            steps.Fuse();
        }
    }
}
