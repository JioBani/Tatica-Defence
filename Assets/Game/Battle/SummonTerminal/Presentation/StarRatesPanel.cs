using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Content.SummonTerminal;
using TMPro;
using UnityEngine;

namespace Tatica.Battle.SummonTerminal.Presentation
{
    /// <summary>현재 배치 레벨의 성급별 등장 확률을 표시하는 패널.</summary>
    public class StarRatesPanel : MonoBehaviour
    {
        /// <summary>1성 등장 확률 텍스트.</summary>
        [SerializeField] private TextMeshProUGUI oneStarRateText;

        /// <summary>2성 등장 확률 텍스트.</summary>
        [SerializeField] private TextMeshProUGUI twoStarRateText;

        /// <summary>3성 등장 확률 텍스트.</summary>
        [SerializeField] private TextMeshProUGUI threeStarRateText;

        private ISummonTerminal _terminal;

        /// <summary>전장을 조립할 때 OnEnable보다 먼저 한 번 부른다.</summary>
        public void SetDependencies(ISummonTerminal terminal)
        {
            _terminal = terminal;
        }

        private void OnEnable()
        {
            _terminal.DeploymentLimitChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            _terminal.DeploymentLimitChanged -= Refresh;
        }

        /// <summary>정해진 확률이 없는 레벨은 모두 1성으로 나오므로 1성 100%로 표시한다.</summary>
        private void Refresh()
        {
            StarRate rate = _terminal.StarRate ?? new StarRate(0, 0f, 0f);
            oneStarRateText.text = $"{rate.OneStar * 100f:F1}%";
            twoStarRateText.text = $"{rate.TwoStar * 100f:F1}%";
            threeStarRateText.text = $"{rate.ThreeStar * 100f:F1}%";
        }
    }
}
