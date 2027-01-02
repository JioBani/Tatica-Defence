using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Battle.SummonTerminal.Domain.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using UnityEngine;

namespace Tatica.Battle.SummonTerminal.Presentation
{
    /// <summary>소환수를 끌어다 놓으면 환원하는 화면 영역. 드래그하는 동안에만 켜진다.</summary>
    public class RefundDropZone : MonoBehaviour
    {
        private Camera _mainCamera;
        private RectTransform _rectTransform;
        private ISummonTerminal _terminal;
        private BubbleMessageSpawner _messages;

        /// <summary>전장을 조립할 때 첫 입력보다 먼저 한 번 부른다.</summary>
        public void SetDependencies(ISummonTerminal terminal, BubbleMessageSpawner messages)
        {
            _terminal = terminal;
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
