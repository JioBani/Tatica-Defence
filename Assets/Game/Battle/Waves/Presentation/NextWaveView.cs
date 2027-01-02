using System.Collections.Generic;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Battle.Waves.Application.Contracts;
using Tatica.Content.Battlefields;
using TMPro;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Waves.Presentation
{
    public class NextWaveView : MonoBehaviour,
        IStateListener<RoundPhase>, IDependencyReceiver<IStateSource<RoundPhase>>, IDependencyReceiver<IRoundContent>
    {
        [SerializeField] private UnitGenerator unitGenerator;

        /// <summary>프리뷰 슬롯의 부모 오브젝트. 자식 Transform들을 슬롯으로 사용한다.</summary>
        [SerializeField] private Transform previewSlotParent;

        /// <summary>다음 웨이브 총 마릿수 요약 텍스트. 프리뷰 표시 시 전체 구성 기준으로 갱신한다.</summary>
        [SerializeField] private TMP_Text totalCountText;

        private readonly List<Transform> _previewSlots = new();
        private readonly List<Unit> _previewUnits = new();

        /// <summary>다음 웨이브 구성을 종류+성급별 그룹·총 마릿수로 조립하는 순수 계층.</summary>
        private readonly WavePlanAssembler _planAssembler = new();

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

            _phases.RegisterListener(this);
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
            _phases.UnregisterListener(this);
        }

        /// <summary>
        /// 다음 웨이브의 침략자를 종류+성급 기준으로 그룹핑하여 미리보기 유닛으로 소환한다.
        /// 각 침략자는 Freeze 상태로 배치되며, 등장 숫자가 CountText로 표시된다.
        /// </summary>
        private void ShowRoundInfo()
        {
            RoundDefinition roundDefinition = _content.GetCurrentRoundDefinition();
            WavePlan plan = _planAssembler.Assemble(roundDefinition);

            int slotIndex = 0;
            foreach (WavePlanGroup group in plan.Groups)
            {
                if (slotIndex >= _previewSlots.Count)
                {
                    break;
                }

                Unit unit = unitGenerator.GenerateInvader(_content.GetInvaderLoadout(group.Invader.Id), group.Star);

                var preview = unit.GetComponent<InvaderPreview>();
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
            totalCountText.text = $"총 {plan.TotalCount}마리";
        }

        /// <summary>
        /// 미리보기 침략자를 모두 비활성화하고 DeSpawn한다.
        /// </summary>
        private void HideRoundInfo()
        {
            foreach (var unit in _previewUnits)
            {
                unit.GetComponent<InvaderPreview>().Deactivate();
                unit.GetComponent<Poolable>().DeSpawn();
            }

            _previewUnits.Clear();

            // 정비 이탈(전투 시작 등) 시 요약도 함께 비워 전투 중 잔여 표기가 남지 않게 한다.
            totalCountText.text = "";
        }
    }
}
