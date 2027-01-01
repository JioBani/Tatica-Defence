using System.Collections.Generic;
using Common.Data.Units.UnitDefinitions;
using Scenes.Battle.Feature.Unit.Defenders;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scenes.Battle.Feature.Markets
{
    /// <summary>
    /// 상점 UI의 소환수 구매 슬롯. 리롤 시 MarketDefenderSlot을 수신하여 표시한다.
    /// </summary>
    public class DefenderSlot : MonoBehaviour
    {
        private SummonCoordinator _summonCoordinator;
        [SerializeField] private SummonedUnitRoster summonedUnitRoster;

        [SerializeField] private Image image;
        [SerializeField] private TextMeshProUGUI purchasedText;
        [SerializeField] private TextMeshProUGUI starText;
        [SerializeField] private TextMeshProUGUI manaText;

        /// <summary>카드 오른쪽 위에 표시되는 역할군 아이콘.</summary>
        [SerializeField] private Image roleGroupIcon;

        [SerializeField] private int index;

        /// <summary>이 슬롯의 번호(0~3, QA 가 slotIndex 로 슬롯 버튼을 찾을 때 사용).</summary>
        public int Index => index;

        /// <summary>현재 슬롯에 장착된 마켓 데이터 (유닛 + 성급).</summary>
        private MarketDefenderSlot _offer;
        private bool IsPurchased { get; set; } = false;

        private void Awake()
        {
            _summonCoordinator = SummonCoordinator.Instance;
        }

        private void OnEnable()
        {
            _summonCoordinator.OnSlotRerolled += OnSlotRerolled;
        }

        private void OnDisable()
        {
            _summonCoordinator.OnSlotRerolled -= OnSlotRerolled;
        }

        private void OnSlotRerolled(List<MarketDefenderSlot> slotList)
        {
            // 자신의 슬롯 번호에 해당하는 데이터 장착
            SetOffer(slotList[index]);
        }

        private void SetOffer(MarketDefenderSlot offer)
        {
            _offer = offer;
            image.sprite = offer.Loadout.Unit.Illustration;
            starText.text = new string('★', offer.Star);
            manaText.text = offer.Loadout.GetCostByStar(offer.Star).ToString();
            SetRoleGroupIcon(offer.Loadout.Unit);
            IsPurchased = false;
            ActivateImage();
        }

        /// <summary>카드 오른쪽 위에 소환수 종류의 역할군 아이콘을 표시한다. 소환 카드는 소환수 전용이므로 역할군이 없으면 데이터 누락이다.</summary>
        private void SetRoleGroupIcon(UnitAsset unit)
        {
            if (roleGroupIcon == null)
            {
                // 비정상 셋업: 카드 프리팹에 역할군 아이콘 Image가 연결되지 않음. 나머지 표시는 진행하되 단서를 남긴다.
                Debug.LogError("[DefenderSlot] roleGroupIcon이 연결되지 않았습니다. 카드 프리팹의 역할군 아이콘 Image 연결을 확인하세요.", this);
            }
            else if (unit.RoleGroup == null)
            {
                // 소환수인데 역할군 미설정 — 데이터 누락이므로 단서를 남기고 빈 슬롯으로 둔다.
                Debug.LogWarning($"[DefenderSlot] 소환수 '{unit.DisplayName}'에 역할군이 설정되지 않았습니다. UnitAsset.RoleGroup을 확인하세요.");
                roleGroupIcon.sprite = null;
                roleGroupIcon.enabled = false;
            }
            else
            {
                // 역할군은 있으나 아이콘이 아직 없으면(아트 미할당) 빈 슬롯으로 둔다.
                roleGroupIcon.sprite = unit.RoleGroup.Icon;
                roleGroupIcon.enabled = unit.RoleGroup.Icon != null;
            }
        }

        public void OnClick()
        {
            if (!IsPurchased)
            {
                Purchase();
            }
        }

        private void Purchase()
        {
            IsPurchased = SummonCoordinator.Instance.BuyDefender(_offer);

            if (IsPurchased)
            {
                DeactivateImage();
            }
        }

        private void DeactivateImage()
        {
            image.gameObject.SetActive(false);
            purchasedText.gameObject.SetActive(true);
        }

        private void ActivateImage()
        {
            image.gameObject.SetActive(true);
            purchasedText.gameObject.SetActive(false);
        }
    }
}
