using Tatica.Battle.Hud.Presentation.Contracts;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Battle.SummonTerminal.Domain.Contracts;
using Tatica.Battle.SummonTerminal.Infrastructure.Contracts;
using TMPro;
using Tatica.Content.Units.Infrastructure;
using Tatica.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace Tatica.Battle.SummonTerminal.Presentation
{
    /// <summary>터미널 한 칸의 소환 카드. 현재 카드와 판매 여부를 표시하고, 누르면 그 카드의 소환을 요청한다.</summary>
    public class SummonOfferView : MonoBehaviour,
        IDependencyReceiver<ISummonTerminal>, IDependencyReceiver<ISummonLoadouts>, IDependencyReceiver<BubbleMessageSpawner>
    {
        [SerializeField] private Image image;
        [SerializeField] private TextMeshProUGUI purchasedText;
        [SerializeField] private TextMeshProUGUI starText;
        [SerializeField] private TextMeshProUGUI manaText;

        /// <summary>카드 오른쪽 위에 표시되는 역할군 아이콘.</summary>
        [SerializeField] private Image roleGroupIcon;

        /// <summary>0부터 세는 터미널 칸.</summary>
        [SerializeField] private int index;

        private ISummonTerminal _terminal;

        /// <summary>지금 보여주는 카드. 누르기 직전에 다시 스캔되면 터미널이 낡은 카드로 거절한다.</summary>
        private SummonOfferId _offerId;

        private ISummonLoadouts _loadouts;
        private BubbleMessageSpawner _messages;

        public void SetDependency(ISummonTerminal terminal)
        {
            _terminal = terminal;
        }

        public void SetDependency(ISummonLoadouts loadouts)
        {
            _loadouts = loadouts;
        }

        public void SetDependency(BubbleMessageSpawner messages)
        {
            _messages = messages;
        }

        private void OnEnable()
        {
            _terminal.OffersChanged += HandleOffersChanged;

            // 드래그하는 동안 꺼져 있었으면 그 사이의 변경을 듣지 못했다. 첫 스캔 전에는 표시할 카드가 없다.
            if (_terminal.Offers.Count > 0)
            {
                HandleOffersChanged();
            }
        }

        private void OnDisable()
        {
            _terminal.OffersChanged -= HandleOffersChanged;
        }

        /// <summary>카드 버튼이 호출한다.</summary>
        public void OnClick()
        {
            if (!_terminal.TrySummon(_offerId, out SummonFailure failure))
            {
                SummonFailureMessage.Show(failure, _messages);
            }
        }

        private void HandleOffersChanged()
        {
            SummonOffer offer = _terminal.Offers[index];
            UnitAsset unit = _loadouts.GetLoadout(offer.UnitDefinitionId).Unit;

            _offerId = offer.Id;
            image.sprite = unit.Illustration;
            starText.text = new string('★', offer.Star);
            manaText.text = offer.Cost.ToString();
            SetRoleGroupIcon(unit);
            image.gameObject.SetActive(!offer.IsSold);
            purchasedText.gameObject.SetActive(offer.IsSold);
        }

        /// <summary>카드 오른쪽 위에 소환수 종류의 역할군 아이콘을 표시한다. 소환 카드는 소환수 전용이므로 역할군이 없으면 데이터 누락이다.</summary>
        private void SetRoleGroupIcon(UnitAsset unit)
        {
            if (roleGroupIcon == null)
            {
                // 비정상 셋업: 카드 프리팹에 역할군 아이콘 Image가 연결되지 않음. 나머지 표시는 진행하되 단서를 남긴다.
                Debug.LogError("[SummonOfferView] roleGroupIcon이 연결되지 않았습니다. 카드 프리팹의 역할군 아이콘 Image 연결을 확인하세요.", this);
            }
            else if (unit.RoleGroup == null)
            {
                // 소환수인데 역할군 미설정 — 데이터 누락이므로 단서를 남기고 빈 슬롯으로 둔다.
                Debug.LogWarning($"[SummonOfferView] 소환수 '{unit.DisplayName}'에 역할군이 설정되지 않았습니다. UnitAsset.RoleGroup을 확인하세요.");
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
    }
}
