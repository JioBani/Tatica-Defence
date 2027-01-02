using System;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;

namespace Tatica.Battle.Rounds.Application
{
    /// <summary>페이즈가 바뀔 때 기능들이 움직이는 순서. 순서가 결과를 바꾸는 단계는 모두 여기서 정한다.</summary>
    internal sealed class BattlePhaseSequence
    {
        private readonly IBattlePhaseSteps _steps;

        public BattlePhaseSequence(IBattlePhaseSteps steps)
        {
            _steps = steps ?? throw new ArgumentNullException(nameof(steps));
        }

        public void Enter(RoundPhase phase, int roundNumber)
        {
            if (phase == RoundPhase.Maintenance)
            {
                // 수입을 지급하고 카드를 스캔한 뒤, 전투 동안 미룬 합성을 처리한다.
                _steps.OpenSummonTerminal(roundNumber);
                _steps.ResumeFusion();
            }
            else if (phase == RoundPhase.Combat)
            {
                // 첫 침략자가 나오기 전에 이번 전투의 시너지를 확정한다.
                _steps.LockSynergies();
                _steps.StartWave();
            }
        }

        public void Exit(RoundPhase phase)
        {
            if (phase == RoundPhase.Maintenance)
            {
                _steps.CloseSummonTerminal();
                _steps.PauseFusion();
            }
            else if (phase == RoundPhase.Combat)
            {
                // 남은 침략자를 치운 뒤, 전투 동안 미룬 시너지 변화를 반영한다.
                _steps.ClearWave();
                _steps.UnlockSynergies();
            }
        }
    }
}
