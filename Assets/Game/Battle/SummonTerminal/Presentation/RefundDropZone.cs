using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Battle.SummonTerminal.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.SummonTerminal.Presentation
{
    /// <summary>소환수를 끌어다 놓으면 환원하는 화면 영역. 드래그하는 동안에만 켜진다.</summary>
    public class RefundDropZone : MonoBehaviour,
        IDependencyReceiver<ISummonTerminal>, IDependencyReceiver<BubbleMessageSpawner>
    {
        private Camera _mainCamera;
        private RectTransform _rectTransform;
        private ISummonTerminal _terminal;
        private BubbleMessageSpawner _messages;

        public void SetDependency(ISummonTerminal terminal)
        {
            _terminal = terminal;
        }

        public void SetDependency(BubbleMessageSpawner messages)
        {
            _messages = messages;
        }

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            _mainCamera = Camera.main;
        }

        /// <summary>소환수가 영역 안에 있으면 환원한다.</summary>
        public void TryRefund(SummonedUnit summonedUnit)
        {
            bool isInside = RectTransformUtility.RectangleContainsScreenPoint(
                _rectTransform,
                _mainCamera.WorldToScreenPoint(summonedUnit.transform.position),
                null
            );

            if (isInside && !_terminal.TryRefund(summonedUnit.SpawnId, out SummonFailure failure))
            {
                SummonFailureMessage.Show(failure, _messages);
            }
        }
    }
}
