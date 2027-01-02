using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;

namespace Tatica.Shared.Infrastructure
{
    public static class DOTweenExtensions
    {
        /// <summary>
        /// DOTween Tween을 UniTask로 변환. 토큰이 취소되면 트윈도 함께 끝내고 취소로 완료한다.
        /// </summary>
        public static async UniTask ToUniTask(this Tween tween, CancellationToken cancellationToken = default)
        {
            if (tween == null || !tween.IsActive())
            {
                return;
            }

            var source = new UniTaskCompletionSource();

            tween.OnComplete(() => source.TrySetResult());
            tween.OnKill(() => source.TrySetCanceled());

            // 이미 취소된 토큰이면 등록하는 즉시 트윈이 끝난다.
            using (cancellationToken.Register(() => tween.Kill()))
            {
                await source.Task;
            }
        }
    }
}
