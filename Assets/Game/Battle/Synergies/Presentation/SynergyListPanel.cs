using System;
using System.Collections.Generic;
using System.Linq;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Content.Synergies.Infrastructure;
using Tatica.Shared;
using UnityEngine;

namespace Tatica.Battle.Synergies.Presentation
{
    /// <summary>
    /// 시너지 목록 패널. 사전 배치된 인디케이터를 시너지 수만큼 활성화하고 클릭 이벤트를 상위에 전달한다.
    /// </summary>
    public class SynergyListPanel : MonoBehaviour, IDependencyReceiver<ISynergyOverview>, IDependencyReceiver<EventBus>
    {
        /// <summary>에디터에서 사전 배치된 인디케이터 배열.</summary>
        [SerializeField] private SynergyIndicator[] indicators;

        /// <summary>인디케이터 클릭 시 해당 SynergyActivation을 전달한다.</summary>
        public event Action<SynergyActivation> OnIndicatorClicked;

        /// <summary>인디케이터가 시너지에 연결되었는지 여부. Start 전에는 표시할 대상이 없다.</summary>
        private bool _isBound;

        /// <summary>다시 켜진 뒤 복원이 남았는지 여부. 부모가 켜지는 중에는 자식 순서를 바꿀 수 없어 같은 프레임의 LateUpdate로 미룬다.</summary>
        private bool _needsRestore;

        private IDisposable _recalculatedSubscription;

        private ISynergyOverview _overview;
        private EventBus _events;

        public void SetDependency(ISynergyOverview overview)
        {
            _overview = overview;
        }

        public void SetDependency(EventBus events)
        {
            _events = events;
        }

        private void Start()
        {
            IReadOnlyDictionary<SynergyAsset, SynergyActivation> activations = _overview.SynergyActivations;

            ValidateIndicators(activations.Count);

            // 시너지 수만큼 인디케이터를 바인딩한다
            int index = 0;
            foreach (SynergyActivation activation in activations.Values)
            {
                indicators[index].Bind(activation);
                index++;
            }

            // 사용하지 않는 인디케이터는 비활성화한다
            for (int i = index; i < indicators.Length; i++)
            {
                indicators[i].gameObject.SetActive(false);
            }

            _isBound = true;
            ConnectClicks();
            RefreshVisibility();
        }

        private void OnEnable()
        {
            _recalculatedSubscription = _events.Subscribe<SynergiesRecalculated>(HandleSynergyRecalculated);

            // 첫 활성화는 Start가 처리한다.
            if (_isBound)
            {
                ConnectClicks();
                _needsRestore = true;
            }
        }

        private void LateUpdate()
        {
            if (_needsRestore)
            {
                _needsRestore = false;
                RestoreIndicators();
            }
        }

        /// <summary>꺼져 있는 동안 놓친 재계산을 현재 값으로 복원한다.</summary>
        private void RestoreIndicators()
        {
            foreach (SynergyIndicator indicator in indicators)
            {
                if (indicator.BoundActivation != null)
                {
                    indicator.Refresh();
                }
            }

            RefreshVisibility();
        }

        private void OnDisable()
        {
            _recalculatedSubscription?.Dispose();
            _recalculatedSubscription = null;

            if (_isBound)
            {
                DisconnectClicks();
            }
        }

        /// <summary>배선이 잘못되면 시너지가 빠지거나 겹쳐 보이므로 아무것도 연결하기 전에 중단한다.</summary>
        private void ValidateIndicators(int requiredCount)
        {
            var positions = new Dictionary<SynergyIndicator, int>();
            for (int i = 0; i < indicators.Length; i++)
            {
                if (indicators[i] == null)
                {
                    throw new InvalidOperationException($"[SynergyListPanel] indicators[{i}]가 비어 있다.");
                }
                if (positions.TryGetValue(indicators[i], out int first))
                {
                    throw new InvalidOperationException(
                        $"[SynergyListPanel] indicators[{first}]와 indicators[{i}]가 같은 인디케이터 '{indicators[i].name}'을 참조한다.");
                }
                positions.Add(indicators[i], i);
            }

            if (indicators.Length < requiredCount)
            {
                throw new InvalidOperationException(
                    $"[SynergyListPanel] 인디케이터가 부족하다(시너지 {requiredCount}개, 인디케이터 {indicators.Length}개).");
            }
        }

        private void ConnectClicks()
        {
            foreach (SynergyIndicator indicator in indicators)
            {
                indicator.OnClicked += HandleIndicatorClicked;
            }
        }

        private void DisconnectClicks()
        {
            foreach (SynergyIndicator indicator in indicators)
            {
                indicator.OnClicked -= HandleIndicatorClicked;
            }
        }

        /// <summary>시너지 재계산 이벤트 수신 시 해당 인디케이터와 가시성, 정렬을 갱신한다.</summary>
        private void HandleSynergyRecalculated(SynergiesRecalculated dto)
        {
            // Start 전의 재계산은 Start가 현재 값을 읽어 반영한다.
            if (!_isBound)
            {
                return;
            }

            foreach (SynergyIndicator indicator in indicators)
            {
                if (indicator.BoundActivation != null && dto.Changed.Contains(indicator.BoundActivation))
                {
                    indicator.Refresh();
                }
            }

            RefreshVisibility();
        }

        /// <summary>카운트가 1 이상인 시너지만 표시하고 정렬한다.</summary>
        private void RefreshVisibility()
        {
            foreach (SynergyIndicator indicator in indicators)
            {
                if (indicator.BoundActivation != null)
                {
                    indicator.gameObject.SetActive(indicator.BoundActivation.Count > 0);
                }
            }

            SortIndicators();
        }

        /// <summary>인디케이터를 활성 상태·진행률·티어·카운트 기준으로 정렬한다.</summary>
        private void SortIndicators()
        {
            // 활성(gameObject.activeSelf == true) 인디케이터만 수집한다
            List<SynergyIndicator> activeIndicators = indicators
                .Where(indicator => indicator.gameObject.activeSelf)
                .ToList();

            // LINQ OrderBy 안정 정렬: 활성 > 진행률 > 티어 단계 > 카운트
            List<SynergyIndicator> sorted = activeIndicators
                .OrderByDescending(indicator => indicator.BoundActivation.ActiveTier.Value.HasValue ? 1 : 0)
                .ThenByDescending(indicator =>
                {
                    if (indicator.BoundActivation.ActiveTier.Value.HasValue)
                    {
                        return CalculateTierProgress(indicator.BoundActivation);
                    }
                    return -1f;
                })
                .ThenByDescending(indicator =>
                {
                    if (indicator.BoundActivation.ActiveTier.Value.HasValue)
                    {
                        return indicator.BoundActivation.ActiveTier.Value.Value.Tier;
                    }
                    return -1;
                })
                .ThenByDescending(indicator => indicator.BoundActivation.Count)
                .ToList();

            // 정렬 결과 순서대로 SetSiblingIndex를 호출하여 LayoutGroup 순서를 반영한다
            for (int i = 0; i < sorted.Count; i++)
            {
                sorted[i].transform.SetSiblingIndex(i);
            }
        }

        /// <summary>정렬에 사용할 활성 시너지의 티어 진행률을 계산한다.</summary>
        private float CalculateTierProgress(SynergyActivation activation)
        {
            IReadOnlyList<SynergyTier> tiers = activation.Definition.Tiers;
            SynergyTier activeTier = activation.ActiveTier.Value.Value;

            // 현재 활성 티어의 인덱스를 찾는다
            int activeTierIndex = -1;
            for (int i = 0; i < tiers.Count; i++)
            {
                if (tiers[i].Tier == activeTier.Tier)
                {
                    activeTierIndex = i;
                    break;
                }
            }

            // 다음 티어가 존재하면 진행률을 계산하고, 없으면 최고 티어 달성이므로 1.0을 반환한다
            int nextTierIndex = activeTierIndex + 1;
            if (nextTierIndex < tiers.Count)
            {
                return (float)activation.Count / tiers[nextTierIndex].RequiredCount;
            }
            else
            {
                return 1.0f;
            }
        }

        /// <summary>인디케이터 클릭을 수신하여 상위 패널에 전달한다. (CD-9)</summary>
        private void HandleIndicatorClicked(SynergyActivation activation)
        {
            OnIndicatorClicked?.Invoke(activation);
        }
    }
}
