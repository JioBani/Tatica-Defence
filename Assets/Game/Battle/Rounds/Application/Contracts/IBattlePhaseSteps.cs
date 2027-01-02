namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>페이즈가 바뀔 때 기능마다 할 일. 부르는 순서는 RoundFlow가 정하고, 구현은 해당 기능을 부르기만 한다.</summary>
    public interface IBattlePhaseSteps
    {
        /// <summary>수입을 지급하고 카드를 스캔한다.</summary>
        void OpenSummonTerminal(int roundNumber);

        void CloseSummonTerminal();

        /// <summary>전투 동안 미룬 합성을 처리하고 새 합성을 받는다.</summary>
        void ResumeFusion();

        void PauseFusion();

        /// <summary>이번 전투의 시너지를 확정한다.</summary>
        void LockSynergies();

        /// <summary>전투 동안 미룬 시너지 변화를 반영한다.</summary>
        void UnlockSynergies();

        void StartWave();

        /// <summary>스폰 예약과 남은 침략자를 치운다.</summary>
        void ClearWave();
    }
}
