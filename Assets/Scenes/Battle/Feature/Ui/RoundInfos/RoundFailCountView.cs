using Scenes.Battle.Feature.Rounds;
using TMPro;
using UnityEngine;

namespace Scenes.Battle.Feature.Ui.RoundInfos
{
    public class RoundFailCountView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI failCountText;

        private void OnEnable()
        {
            RoundCoordinator.Instance.RoundFailCount.OnChange += OnRoundFailCountChange;
            UpdateText();
        }

        private void OnDisable()
        {
            // 씬 언로드(재도전 재로드 등) 시 RoundCoordinator가 먼저 파괴될 수 있어 존재를 확인한다.
            if (RoundCoordinator.Instance != null)
            {
                RoundCoordinator.Instance.RoundFailCount.OnChange -= OnRoundFailCountChange;
            }
        }

        private void OnRoundFailCountChange(int _)
        {
            UpdateText();
        }

        private void UpdateText()
        {
            failCountText.text = $"남은 패배 횟수 : {RoundCoordinator.Instance.RemainingFailCount}";
        }
    }
}
