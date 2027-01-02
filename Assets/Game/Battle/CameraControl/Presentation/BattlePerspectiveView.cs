// ─────────────────────────────────────────────
// BattlePerspectiveView: 카메라 전환 버튼 UI와 라운드 정보 표시를 관리한다.
// ─────────────────────────────────────────────
using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Content.Battlefields;
using TMPro;
using Tatica.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace Tatica.Battle.CameraControl.Presentation
{
    public class BattlePerspectiveView : MonoBehaviour,
        IStateListener<RoundPhase>, IDependencyReceiver<IStateSource<RoundPhase>>, IDependencyReceiver<IRoundContent>
    {
        [SerializeField] private bool isEnemySideView;
        [SerializeField] private TextMeshProUGUI buttonText;
        [SerializeField] private GameObject roundPanel;
        [SerializeField] private TextMeshProUGUI roundInfoText;
        [SerializeField] private BattleCameraController battleCameraController;

        /// <summary>카메라 전환 버튼. 전투 페이즈에서는 비활성화된다.</summary>
        [SerializeField] private Button cameraToggleButton;

        private IStateSource<RoundPhase> _phases;
        private IRoundContent _content;

        public void SetDependency(IStateSource<RoundPhase> phases)
        {
            _phases = phases;
        }

        public void SetDependency(IRoundContent content)
        {
            _content = content;
        }

        private void Awake()
        {
            _phases.RegisterListener(this);
        }

        // IStateListener 명시적 구현
        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Maintenance)
            {
                cameraToggleButton.interactable = true;
                SetRoundInfo();
            }

            if (phaseType == RoundPhase.Ready || phaseType == RoundPhase.Combat)
            {
                ResetPreviewState();
                cameraToggleButton.interactable = false;
            }
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType)
        {
            // Run 단계에서는 특별한 동작 없음
        }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType)
        {
            // Exit 단계에서는 특별한 동작 없음
        }

        private void OnDestroy()
        {
            _phases.UnregisterListener(this);
        }

        public void SwitchView()
        {
            isEnemySideView = !isEnemySideView;

            if (isEnemySideView)
            {
                battleCameraController.ShowInvaderSide();
                buttonText.text = "아군 진영";
                roundPanel.SetActive(true);
            }
            else
            {
                battleCameraController.ShowSummonedUnitSide();
                buttonText.text = "적 진영";
                roundPanel.SetActive(false);
            }
        }

        /// <summary>프리뷰 상태를 초기화한다. 카메라 이동은 BattleCameraController가 처리한다.</summary>
        private void ResetPreviewState()
        {
            if (isEnemySideView)
            {
                isEnemySideView = false;
                buttonText.text = "적 진영";
                roundPanel.SetActive(false);
            }
        }

        /// <summary>
        /// 라운드 데이터 UI 세팅
        /// </summary>
        void SetRoundInfo()
        {
            RoundDefinition roundDefinition = _content.GetCurrentRoundDefinition();

            Dictionary<string, int> enemyInfos = roundDefinition.Spawns
                .GroupBy(spawn => spawn.Invader.DisplayName)
                .ToDictionary(group => group.Key, group => group.Sum(spawn => spawn.Count));

            roundInfoText.text = String.Empty;

            foreach (var pair in enemyInfos)
            {
                roundInfoText.text += $"{pair.Key} x {pair.Value}, ";
            }
        }
    }
}


