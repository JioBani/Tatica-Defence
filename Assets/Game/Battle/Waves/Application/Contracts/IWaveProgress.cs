namespace Tatica.Battle.Waves.Application.Contracts
{
    /// <summary>한 전투의 웨이브 진행. 남은 침략자 수를 세고 웨이브가 끝났는지 판정한다.</summary>
    public interface IWaveProgress
    {
        /// <summary>아직 나오지 않은 침략자를 포함해 처치하지 않은 수. 전투가 아니면 0이다.</summary>
        int RemainingCount { get; }

        /// <summary>새 전투의 웨이브를 시작한다. 이전 전투의 기록은 남지 않는다.</summary>
        /// <param name="totalCount">이번 웨이브에 나올 침략자 수.</param>
        void Begin(int totalCount);

        /// <summary>침략자 하나의 처치를 센다. 남은 침략자가 없으면 세지 않고 false다.</summary>
        bool TryRecordDefeat();

        /// <summary>예정한 침략자를 모두 내보냈고 전장에 남은 침략자가 없으면 웨이브를 완료한다. 한 전투에서 한 번만 true다.</summary>
        bool TryComplete(bool isSpawnFinished, bool hasActiveInvader);

        /// <summary>전투가 끝나 진행을 버린다. 다시 시작할 때까지 완료되지 않는다.</summary>
        void End();
    }
}
