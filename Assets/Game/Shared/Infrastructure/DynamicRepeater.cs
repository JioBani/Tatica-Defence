using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace Tatica.Shared.Infrastructure
{
    public sealed class DynamicRepeater : IDisposable
    {
        private readonly Func<UniTask> _job;           // 매 틱 실행할 비동기 작업
        private readonly Func<TimeSpan> _intervalNow;  // 현재 간격을 제공(외부에서 값만 변경)
        private CancellationTokenSource _stopCts;
        private bool _running;

        /// <param name="intervalNow">현재 주기를 반환하는 함수(예: () => TimeSpan.FromSeconds(currentSec))</param>
        /// <param name="job">매 틱 실행할 작업</param>
        public DynamicRepeater(Func<TimeSpan> intervalNow, Func<UniTask> job)
        {
            _intervalNow = intervalNow ?? throw new ArgumentNullException(nameof(intervalNow));
            _job = job ?? throw new ArgumentNullException(nameof(job));
        }

        public void Start()
        {
            if (_running) return;
            _running = true;
            _stopCts = new CancellationTokenSource();
            RunAsync(_stopCts.Token).Forget();
        }

        public void Stop()
        {
            if (!_running) return;
            _stopCts.Cancel();
        }

        public void Dispose()
        {
            Stop();
            _stopCts?.Dispose();
            _stopCts = null;
            _running = false;
        }

        private async UniTaskVoid RunAsync(CancellationToken stopToken)
        {
            try
            {
                while (!stopToken.IsCancellationRequested)
                {
                    await _job();

                    var interval = _intervalNow.Invoke();
                    if (interval < TimeSpan.Zero) interval = TimeSpan.Zero;

                    await UniTask.Delay(interval, cancellationToken: stopToken);
                }
            }
            catch (OperationCanceledException) { /* 정상 종료 */ }
            finally
            {
                _running = false;
            }
        }
    }
}
