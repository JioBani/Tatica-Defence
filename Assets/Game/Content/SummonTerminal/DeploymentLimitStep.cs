namespace Tatica.Content.SummonTerminal
{
    /// <summary>배치 상한을 한 번 늘린 뒤의 상한과 그 비용.</summary>
    public readonly struct DeploymentLimitStep
    {
        public DeploymentLimitStep(int limit, int cost)
        {
            Limit = limit;
            Cost = cost;
        }

        public int Limit { get; }

        public int Cost { get; }
    }
}
