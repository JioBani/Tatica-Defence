using System;
using System.Collections.Generic;
using System.Linq;

namespace Tatica.Content.SummonTerminal
{
    /// <summary>처음 배치 상한과, 순서대로 사는 배치 상한 증가. 만든 뒤에는 바뀌지 않는다.</summary>
    public sealed class DeploymentLimitDefinition
    {
        public DeploymentLimitDefinition(int initialLimit, IEnumerable<DeploymentLimitStep> steps)
        {
            InitialLimit = initialLimit;
            Steps = Array.AsReadOnly((steps ?? Enumerable.Empty<DeploymentLimitStep>()).ToArray());
            if (Steps.Count == 0)
            {
                throw new ArgumentException("배치 상한 증가 단계가 비어 있다.", nameof(steps));
            }
        }

        public int InitialLimit { get; }

        public IReadOnlyList<DeploymentLimitStep> Steps { get; }
    }
}
