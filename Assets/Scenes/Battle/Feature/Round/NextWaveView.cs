using System.Collections.Generic;
using Scenes.Battle.Feature.Aggressors;
using Scenes.Battle.Feature.Units;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Content.Battlefields;
using TMPro;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Scenes.Battle.Feature.Rounds
{
    public class NextWaveView : MonoBehaviour, IStateListener<RoundPhase>
    {
        [SerializeField] private UnitGenerator unitGenerator;

        /// <summary>프리뷰 슬롯의 부모 오브젝트. 자식 Transform들을 슬롯으로 사용한다.</summary>
        [SerializeField] private Transform previewSlotParent;

        /// <summary>다음 웨이브 총 마릿수 요약 텍스트. 프리뷰 표시 시 전체 구성 기준으로 갱신한다.</summary>
        [SerializeField] private TMP_Text totalCountText;

         private readonly List<Transform> _previewSlots = new();
        private readonly List<Feature.Units.Unit> _previewUnits = new();

        /// <summary>다음 웨이브 구성을 종류+성급별 그룹·총 마릿수로 조립하는 순수 계층.</summary>
        private readonly NextWaveCompositionAssembler _compositionAssembler = new();

        private void Awake()
        {
            // 자식 Transform을 수집하고, 왼→오른(X 오름) → 위→아래(Y 내림) 순으로 정렬하여
            // 왼쪽 열부터 위에서 아래로 채우는 배치 순서를 보장한다.
            foreach (var child in previewSlotParent.ChildrenForward())
            {
                _previewSlots.Add(child);
            }

            _previewSlots.Sort((a, b) =>
            {
                int xCompare = a.position.x.CompareTo(b.position.x);
                return xCompare != 0 ? xCompare : b.position.y.CompareTo(a.position.y);
            });

            RoundCoordinator.Instance.RegisterListener(this);
        }

        void IStateListener<RoundPhase>.OnStateEnter(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Maintenance)
            {
                ShowRoundInfo();
            }
        }

        void IStateListener<RoundPhase>.OnStateRun(RoundPhase phaseType)
        {
        }

        void IStateListener<RoundPhase>.OnStateExit(RoundPhase phaseType)
        {
            if (phaseType == RoundPhase.Maintenance)
            {
                HideRoundInfo();
            }
        }

        private void OnDestroy()
        {
            // 씬 언로드(재도전 재로드 등) 시 RoundCoordinator가 먼저 파괴될 수 있어 존재를 확인한다.
            if (RoundCoordinator.Instance != null)
            {
                RoundCoordinator.Instance.UnregisterListener(this);
            }
        }

        /// <summary>
        /// 다음 웨이브의 침략자를 종류+성급 기준으로 그룹핑하여 프리뷰 Aggressor를 소환한다.
        /// 각 Aggressor는 Freeze 상태로 배치되며, 등장 숫자가 CountText로 표시된다.
        /// </summary>
        private void ShowRoundInfo()
        {
            RoundDefinition roundDefinition = RoundCoordinator.Instance.GetCurrentRoundDefinition();
            NextWaveComposition composition = _compositionAssembler.Assemble(roundDefinition);

            int slotIndex = 0;
            foreach (NextWaveAggressorGroup group in composition.Groups)
            {
                if (slotIndex >= _previewSlots.Count)
                {
                    break;
                }

                Feature.Units.Unit unit = unitGenerator.GenerateAggressor(
                    RoundCoordinator.Instance.GetInvaderLoadout(group.Aggressor.Id), group.Star);

                var preview = unit.GetComponent<AggressorPreview>();
                preview.Activate(group.Count);

                Transform slot = _previewSlots[slotIndex];
                unit.transform.position = new Vector3(
                    slot.position.x,
                    slot.position.y,
                    unit.transform.position.z);

                _previewUnits.Add(unit);
                slotIndex++;
            }

            // 총 마릿수는 슬롯 절삭(초과 그룹 미표시)과 무관하게 전체 구성 기준으로 표시한다.
            totalCountText.text = $"총 {composition.TotalCount}마리";
        }

        /// <summary>
        /// 프리뷰 Aggressor를 모두 비활성화하고 DeSpawn한다.
        /// </summary>
        private void HideRoundInfo()
        {
            foreach (var unit in _previewUnits)
            {
                unit.GetComponent<AggressorPreview>().Deactivate();
                unit.GetComponent<Poolable>().DeSpawn();
            }

            _previewUnits.Clear();

            // 정비 이탈(전투 시작 등) 시 요약도 함께 비워 전투 중 잔여 표기가 남지 않게 한다.
            totalCountText.text = "";
        }
    }
}
