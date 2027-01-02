namespace Tatica.Battle.SummonTerminal.Domain.Contracts
{
    /// <summary>스캔이 쓰는 난수.</summary>
    public interface ISummonRandom
    {
        /// <summary>0 이상 count 미만의 정수를 고르게 뽑는다.</summary>
        int PickIndex(int count);

        /// <summary>0부터 1까지의 값을 뽑는다.</summary>
        float PickRate();
    }
}
