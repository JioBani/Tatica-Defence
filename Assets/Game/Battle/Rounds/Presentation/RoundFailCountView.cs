using TMPro;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using UnityEngine;

namespace Tatica.Battle.Rounds.Presentation
{
    public class RoundFailCountView : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI failCountText;

        private RoundCoordinator _roundCoordinator;

        /// <summary>전장을 조립할 때 OnEnable보다 먼저 한 번 부른다.</summary>
        public void SetDependencies(RoundCoordinator roundCoordinator)
        {
            _roundCoordinator = roundCoordinator;
        }

        private void OnEnable()
        {
            _roundCoordinator.RoundFailCount.OnChange += OnRoundFailCountChange;
            // 엑스트라에 들어가면 누적 패배가 그대로여도 남은 횟수가 0이 된다.
            _roundCoordinator.IsExtraRoundActive.OnChange += OnExtraRoundActiveChange;
            UpdateText();
        }

        private void OnDisable()
        {
            _roundCoordinator.RoundFailCount.OnChange -= OnRoundFailCountChange;
            _roundCoordinator.IsExtraRoundActive.OnChange -= OnExtraRoundActiveChange;
        }

        private void OnRoundFailCountChange(int _)
        {
            UpdateText();
        }

        private void OnExtraRoundActiveChange(bool _)
        {
            UpdateText();
        }

        private void UpdateText()
        {
            failCountText.text = $"남은 패배 횟수 : {_roundCoordinator.RemainingFailCount}";
        }
    }
}
