using System.Collections.Generic;
using Tatica.Battle.Rounds.Application.Contracts;

namespace Tatica.Tests.Editor.Battle.Rounds
{
    /// <summary>기능을 움직이지 않고 불린 단계를 기록한다.</summary>
    public sealed class FakePhaseSteps : IBattlePhaseSteps
    {
        private readonly List<string> _trace;

        public FakePhaseSteps(List<string> trace = null)
        {
            _trace = trace ?? new List<string>();
        }

        public void OpenSummonTerminal(int roundNumber)
        {
            _trace.Add($"{nameof(OpenSummonTerminal)} {roundNumber}");
        }

        public void CloseSummonTerminal()
        {
            _trace.Add(nameof(CloseSummonTerminal));
        }

        public void ResumeFusion()
        {
            _trace.Add(nameof(ResumeFusion));
        }

        public void PauseFusion()
        {
            _trace.Add(nameof(PauseFusion));
        }

        public void LockSynergies()
        {
            _trace.Add(nameof(LockSynergies));
        }

        public void UnlockSynergies()
        {
            _trace.Add(nameof(UnlockSynergies));
        }

        public void StartWave()
        {
            _trace.Add(nameof(StartWave));
        }

        public void ClearWave()
        {
            _trace.Add(nameof(ClearWave));
        }
    }
}
