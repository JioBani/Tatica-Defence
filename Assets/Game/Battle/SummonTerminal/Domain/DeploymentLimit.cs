using System;
using Tatica.Content.SummonTerminal;

namespace Tatica.Battle.SummonTerminal.Domain
{
    /// <summary>전장에 놓을 수 있는 소환수 수와 그 레벨의 원본. 정해진 순서대로만 늘어난다.</summary>
    public sealed class DeploymentLimit
    {
        private readonly DeploymentLimitDefinition _definition;
        private int _increaseCount;

        public DeploymentLimit(DeploymentLimitDefinition definition)
        {
            _definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Limit = definition.InitialLimit;
        }

        public int Limit { get; private set; }

        /// <summary>1부터 센다. 스캔의 성급 확률을 정한다.</summary>
        public int Level => _increaseCount + 1;

        public bool IsMax => _increaseCount >= _definition.Steps.Count;

        /// <summary>다음 증가의 비용. 더 늘릴 수 없으면 0이다.</summary>
        public int NextCost => IsMax ? 0 : _definition.Steps[_increaseCount].Cost;

        public void Increase()
        {
            if (IsMax)
            {
                throw new InvalidOperationException("배치 상한을 더 늘릴 수 없다.");
            }
            Limit = _definition.Steps[_increaseCount].Limit;
            _increaseCount++;
        }
    }
}
