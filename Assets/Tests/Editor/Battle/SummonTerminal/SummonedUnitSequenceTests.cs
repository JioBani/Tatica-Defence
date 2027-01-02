using System.Collections.Generic;
using NUnit.Framework;
using Tatica.Battle.SummonTerminal.Application;
using Tatica.Battle.SummonTerminal.Application.Contracts;

namespace Tatica.Tests.Editor.Battle.SummonTerminal
{
    /// <summary>새로 보유한 소환수에 이어지는 일의 순서를 검사한다.</summary>
    public class SummonedUnitSequenceTests
    {
        [Test]
        public void Run_NewUnit_AssignsSynergiesBeforeFusion()
        {
            var steps = new RecordingSteps();

            SummonedUnitSequence.Run(steps);

            Assert.That(steps.Calls, Is.EqualTo(new[] { "시너지 할당", "합성" }));
        }

        private sealed class RecordingSteps : ISummonedUnitSteps
        {
            public List<string> Calls { get; } = new List<string>();

            public void AssignSynergies()
            {
                Calls.Add("시너지 할당");
            }

            public void Fuse()
            {
                Calls.Add("합성");
            }
        }
    }
}
