using DG.Tweening;
using TMPro;
using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Hud.Presentation
{
    [RequireComponent(typeof(CanvasGroup))]
    [RequireComponent(typeof(Poolable))]
    public class BubbleMessage : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI messageText;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Poolable poolable;

        private Sequence _sequence;

        public void Play(string text, BubbleMessageConfig config, BubbleMessageParams param)
        {
            messageText.text = text;
            messageText.color = param.Color ?? config.defaultColor;
            messageText.fontSize = param.FontSize ?? config.defaultFontSize;

            canvasGroup.alpha = 1f;

            float duration = param.Duration ?? config.duration;
            float floatDist = param.FloatDistance ?? config.floatDistance;
            float fadeDelay = duration * config.fadeStartRatio;
            float fadeDuration = duration - fadeDelay;

            _sequence?.Kill();

            _sequence = DOTween.Sequence();

            // HUD가 꺼져 있으면 Awake가 아직 실행되지 않았을 수 있어 재생할 때 읽는다.
            var rect = (RectTransform)transform;
            _sequence.Join(
                DOTween.To(() => rect.anchoredPosition, position => rect.anchoredPosition = position,
                        new Vector2(0f, floatDist), duration)
                    .SetOptions(AxisConstraint.Y)
                    .SetTarget(rect)
                    .SetRelative(true)
                    .SetEase(config.moveEase)
            );

            _sequence.Insert(fadeDelay,
                DOTween.To(() => canvasGroup.alpha, alpha => canvasGroup.alpha = alpha, 0f, fadeDuration)
                    .SetTarget(canvasGroup)
                    .SetEase(config.fadeEase)
            );

            _sequence.OnComplete(() =>
            {
                _sequence = null;
                poolable.DeSpawn();
            });
        }

        private void OnDisable()
        {
            _sequence?.Kill();
            _sequence = null;
        }
    }
}
