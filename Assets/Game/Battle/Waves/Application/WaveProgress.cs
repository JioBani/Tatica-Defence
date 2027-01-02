using Tatica.Battle.Waves.Application.Contracts;

namespace Tatica.Battle.Waves.Application
{
    /// <inheritdoc/>
    public sealed class WaveProgress : IWaveProgress
    {
        private int _totalCount;
        private int _defeatedCount;

        /// <summary>시작했고 아직 완료하거나 버리지 않았는지 나타낸다.</summary>
        private bool _isRunning;

        /// <inheritdoc/>
        public int RemainingCount => _totalCount - _defeatedCount;

        /// <inheritdoc/>
        public void Begin(int totalCount)
        {
            _totalCount = totalCount;
            _defeatedCount = 0;
            _isRunning = true;
        }

        /// <inheritdoc/>
        public bool TryRecordDefeat()
        {
            bool isRecorded = RemainingCount > 0;
            if (isRecorded)
            {
                _defeatedCount++;
            }
            return isRecorded;
        }

        /// <inheritdoc/>
        public bool TryComplete(bool isSpawnFinished, bool hasActiveInvader)
        {
            // 처치를 알린 뒤에도 쓰러지는 동안은 전장에 남아 있으므로 남은 수가 아니라 활성 여부로 판정한다.
            bool isCompleted = _isRunning && isSpawnFinished && !hasActiveInvader;
            if (isCompleted)
            {
                _isRunning = false;
            }
            return isCompleted;
        }

        /// <inheritdoc/>
        public void End()
        {
            _totalCount = 0;
            _defeatedCount = 0;
            _isRunning = false;
        }
    }
}
