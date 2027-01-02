namespace Tatica.Battle.Waves.Infrastructure
{
    /// <summary>한 전투에서 침략자를 내보내는 진행 상태.</summary>
    public enum WaveState
    {
        Waiting,

        /// <summary>스폰 중.</summary>
        Spawning,

        /// <summary>스폰 완료.</summary>
        Spawned,

        /// <summary>처치 완료.</summary>
        Completed,
    }
}
