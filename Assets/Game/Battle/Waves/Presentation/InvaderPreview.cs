using TMPro;
using Tatica.Battle.Units.Infrastructure.Contracts;
using UnityEngine;

namespace Tatica.Battle.Waves.Presentation
{
    /// <summary>다음 웨이브 미리보기로 세워 둔 침략자를 멈추고 등장 숫자를 표시한다.</summary>
    public class InvaderPreview : MonoBehaviour
    {
        private ActionStateController _actionStateController;
        [SerializeField] private TextMeshPro countText;

        private void Awake()
        {
            _actionStateController = GetComponent<ActionStateController>();
        }

        /// <summary>
        /// 프리뷰 모드를 활성화한다. Freeze 상태로 전환하고 등장 숫자를 표시한다.
        /// </summary>
        /// <param name="count">해당 그룹의 침략자 등장 숫자.</param>
        public void Activate(int count)
        {
            _actionStateController.FreezeForPreview();
            countText.gameObject.SetActive(true);
            countText.text = $"x {count}";
        }

        /// <summary>
        /// 프리뷰 모드를 비활성화한다. CountText를 숨긴다.
        /// </summary>
        public void Deactivate()
        {
            countText.gameObject.SetActive(false);
            countText.text = "";
        }
    }
}
