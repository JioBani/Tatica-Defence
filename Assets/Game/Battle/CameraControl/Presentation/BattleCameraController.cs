// ─────────────────────────────────────────────
// BattleCameraController: 페이즈별 카메라 전환과 아군/침략자 뷰 전환을 담당한다.
// ─────────────────────────────────────────────
using DG.Tweening;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.CameraControl.Presentation
{
    public class BattleCameraController : MonoBehaviour, IStateListener<RoundPhase>
    {
        private const float TransitionDuration = 0.5f;

        private Camera _mainCamera;
        private RoundCoordinator _roundCoordinator;

        /// <summary>전장을 조립할 때 Awake보다 먼저 한 번 부른다.</summary>
        public void SetDependencies(RoundCoordinator roundCoordinator)
        {
            _roundCoordinator = roundCoordinator;
        }

        private void Awake()
        {
            _mainCamera = Camera.main;
            _roundCoordinator.RegisterListener(this);
        }

        // IStateListener 명시적 구현
        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Combat)
            {
                SetCombatMode();
            }
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType)
        {
            // Run 단계에서는 특별한 동작 없음
        }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Combat)
            {
                SetMaintenanceMode();
            }
        }

        private void OnDestroy()
        {
            _roundCoordinator.UnregisterListener(this);
        }

        private void SetCombatMode()
        {
            KillActiveTweens();
            Play(_mainCamera.DOOrthoSize(4.0f, TransitionDuration));
            Play(_mainCamera.transform.DOMoveX(1.5f, TransitionDuration));
        }

        private void SetMaintenanceMode()
        {
            KillActiveTweens();
            Play(_mainCamera.DOOrthoSize(3.3f, TransitionDuration));
            Play(_mainCamera.transform.DOMoveX(0f, TransitionDuration));
        }

        /// <summary>침략자 프리뷰 카메라 위치(X=3)로 이동한다.</summary>
        public void ShowInvaderSide()
        {
            KillActiveTweens();
            Play(_mainCamera.transform.DOMoveX(3f, TransitionDuration));
        }

        /// <summary>아군 배치 카메라 위치(X=0)로 이동한다.</summary>
        public void ShowSummonedUnitSide()
        {
            KillActiveTweens();
            Play(_mainCamera.transform.DOMoveX(0f, TransitionDuration));
        }

        /// <summary>전환 중 씬이 바뀌면 카메라가 이 객체보다 먼저 파괴될 수 있어 트윈 수명을 카메라에 묶는다.</summary>
        private void Play(Tween transition)
        {
            transition
                .SetEase(Ease.InOutSine)
                .SetUpdate(UpdateType.Late, isIndependentUpdate: false)
                .SetLink(_mainCamera.gameObject);
        }

        /// <summary>진행 중인 카메라 DOTween 애니메이션을 모두 중단한다.</summary>
        private void KillActiveTweens()
        {
            _mainCamera.DOKill();
            _mainCamera.transform.DOKill();
        }
    }
}
