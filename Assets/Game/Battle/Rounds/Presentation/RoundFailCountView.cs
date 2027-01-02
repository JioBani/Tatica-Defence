using TMPro;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.Rounds.Presentation
{
    public class RoundFailCountView : MonoBehaviour, IDependencyReceiver<IRoundStatus>
    {
        [SerializeField] private TextMeshProUGUI failCountText;

        private IRoundStatus _round;

        public void SetDependency(IRoundStatus round)
        {
            _round = round;
        }

        private void OnEnable()
        {
            _round.FailureCount.OnChange += OnRoundFailCountChange;
            // 엑스트라에 들어가면 누적 패배가 그대로여도 남은 횟수가 0이 된다.
            _round.IsExtraActive.OnChange += OnExtraRoundActiveChange;
            UpdateText();
        }

        private void OnDisable()
        {
            _round.FailureCount.OnChange -= OnRoundFailCountChange;
            _round.IsExtraActive.OnChange -= OnExtraRoundActiveChange;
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
            failCountText.text = $"남은 패배 횟수 : {_round.RemainingFailureCount}";
        }
    }
}
