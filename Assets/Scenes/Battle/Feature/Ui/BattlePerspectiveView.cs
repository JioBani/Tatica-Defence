// ─────────────────────────────────────────────
// BattlePerspectiveView: 카메라 전환 버튼 UI와 라운드 정보 표시를 관리한다.
// ─────────────────────────────────────────────
using System;
using System.Collections.Generic;
using System.Linq;
using Common.Data.Battlefields;
using Common.Scripts.StateBase;
using Scenes.Battle.Feature.CameraControl;
using Tatica.Battle.Rounds.Domain.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scenes.Battle.Feature.Rounds.Ui
{
    public class BattlePerspectiveView : MonoBehaviour, IStateListener<RoundPhase>
    {
        [SerializeField] private bool isEnemySideView;
        [SerializeField] private TextMeshProUGUI buttonText;
        [SerializeField] private GameObject roundPanel;
        [SerializeField] private TextMeshProUGUI roundInfoText;
        [SerializeField] private BattleCameraController battleCameraController;

        /// <summary>카메라 전환 버튼. 전투 페이즈에서는 비활성화된다.</summary>
        [SerializeField] private Button cameraToggleButton;

        public Action<bool> switchViewEvent;

        private void Awake()
        {
            // IStateListener 등록
            RoundCoordinator.Instance.RegisterListener(this);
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
            // 씬 언로드(재도전 재로드 등) 시 RoundCoordinator가 먼저 파괴될 수 있어 존재를 확인한다.
            if (RoundCoordinator.Instance != null)
            {
                RoundCoordinator.Instance.UnregisterListener(this);
            }
        }

        public void SwitchView()
        {
            isEnemySideView = !isEnemySideView;

            if (isEnemySideView)
            {
                battleCameraController.ShowAggressorSide();
                buttonText.text = "아군 진영";
                roundPanel.SetActive(true);
            }
            else
            {
                battleCameraController.ShowDefenderSide();
                buttonText.text = "적 진영";
                roundPanel.SetActive(false);
            }
            
            switchViewEvent?.Invoke(isEnemySideView);
        }

        /// <summary>프리뷰 상태를 초기화한다. 카메라 이동은 BattleCameraController가 처리한다.</summary>
        private void ResetPreviewState()
        {
            if (!isEnemySideView) return;

            isEnemySideView = false;
            buttonText.text = "적 진영";
            roundPanel.SetActive(false);
            switchViewEvent?.Invoke(false);
        }

        /// <summary>
        /// 라운드 데이터 UI 세팅
        /// </summary>
        void SetRoundInfo()
        {
            RoundDefinition roundDefinition = RoundCoordinator.Instance.GetCurrentRoundDefinition();

            Dictionary<string, int> enemyInfos = roundDefinition.spawnEntries
                .GroupBy(spawn => spawn.aggressor.Unit.DisplayName)
                .ToDictionary(group => group.Key, group => group.Sum(spawn => spawn.SpawnCount));

            roundInfoText.text = String.Empty;

            foreach (var pair in enemyInfos)
            {
                roundInfoText.text += $"{pair.Key} x {pair.Value}, ";
            }
        }
    }
}


