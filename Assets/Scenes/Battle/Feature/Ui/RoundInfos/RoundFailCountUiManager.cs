using Scenes.Battle.Feature.Rounds;
using TMPro;
using UnityEngine;

namespace Scenes.Battle.Feature.Ui.RoundInfos
{
    public class RoundFailCountUiManager : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI failCountText;

        private void OnEnable()
        {
            RoundManager.Instance.RoundFailCount.OnChange += OnRoundFailCountChange;
            UpdateText();
        }

        private void OnDisable()
        {
            // 씬 언로드(재도전 재로드 등) 시 RoundManager가 먼저 파괴될 수 있어 존재를 확인한다.
            if (RoundManager.Instance != null)
            {
                RoundManager.Instance.RoundFailCount.OnChange -= OnRoundFailCountChange;
            }
        }

        private void OnRoundFailCountChange(int _)
        {
            UpdateText();
        }

        private void UpdateText()
        {
            failCountText.text = $"남은 패배 횟수 : {RoundManager.Instance.RemainingFailCount}";
        }
    }
}
