using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Tatica.Battle.Hud.Presentation.Contracts
{
    /// <summary>
    /// 전투 HUD의 안내와 결과 화면을 한 번에 하나씩 표시한다.
    /// HUD가 꺼지거나 파괴되면 대기 중인 표시를 버리고 실행 중인 표시를 취소한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleUiQueue : MonoBehaviour
    {
        private readonly Queue<Func<CancellationToken, UniTask>> _pending = new();

        private bool _isOpen;

        /// <summary>현재 실행 묶음. 취소된 뒤 늦게 끝난 실행과 새 실행을 구별하는 기준이기도 하다.</summary>
        private CancellationTokenSource _run;

        private void OnEnable()
        {
            _isOpen = true;
        }

        private void OnDisable()
        {
            _isOpen = false;
            Clear();
        }

        /// <summary>표시를 추가한다. 실행 중인 표시가 없으면 호출한 자리에서 바로 시작한다. HUD가 꺼져 있으면 경고를 남기고 버린다.</summary>
        public void Enqueue(Func<CancellationToken, UniTask> display)
        {
            if (display == null)
            {
                throw new ArgumentNullException(nameof(display));
            }
            if (!_isOpen)
            {
                Debug.LogWarning("[BattleUiQueue] HUD가 꺼져 있어 표시 요청을 버린다.", this);
                return;
            }

            _pending.Enqueue(display);
            if (_run == null)
            {
                RunAsync().Forget();
            }
        }

        /// <summary>대기 중인 표시를 버리고 실행 중인 표시를 취소한다.</summary>
        public void Clear()
        {
            _pending.Clear();

            // 취소 콜백에서 큐를 다시 호출해도 끝난 실행을 건드리지 않도록 먼저 떼어 낸다.
            CancellationTokenSource run = _run;
            _run = null;
            if (run != null)
            {
                run.Cancel();
                run.Dispose();
            }
        }

        private async UniTaskVoid RunAsync()
        {
            var run = new CancellationTokenSource();
            CancellationToken cancellationToken = run.Token;
            _run = run;

            // 취소를 무시하고 늦게 끝난 표시가 있어도 그 실행은 새 대기열을 꺼내지 않는다.
            while (_run == run && _pending.Count > 0)
            {
                Func<CancellationToken, UniTask> display = _pending.Dequeue();
                try
                {
                    await display(cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    // 큐를 비운 경우에는 반복이 끝나고, 표시 하나만 중단된 경우에는 다음 표시로 넘어간다.
                }
                catch (Exception exception)
                {
                    // 표시 하나의 오류로 이후 안내와 결과 화면이 막히지 않게 한다.
                    Debug.LogException(exception, this);
                }
            }

            if (_run == run)
            {
                _run = null;
                run.Dispose();
            }
        }
    }
}
