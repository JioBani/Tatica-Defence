using System.Collections.Generic;
using Tatica.Battle.Fusion.Infrastructure.Contracts;
using Tatica.Battle.Units.Application.Contracts;
using Tatica.Battle.Units.Infrastructure.Contracts;
using Tatica.Content.Skills.Infrastructure;
using Tatica.Content.Units;
using TMPro;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEngine;
using UnityEngine.UI;

namespace Tatica.Battle.Units.Presentation.Stats
{
    public class StatInfoPanel : MonoBehaviour
    {
        [Header("Header")]
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Image[] starImages;
        [SerializeField] private TMP_Text reinforcementText;
        [SerializeField] private Button closeButton;

        [Header("Body")]
        [SerializeField] private Image illustrationImage;

        [Header("Stats")]
        [SerializeField] private StatCell statCellPrefab;
        [SerializeField] private Transform statGrid;
        [SerializeField] private Transform subStatGrid;

        [Header("Skill")]
        /// <summary>스킬 섹션 루트. 스킬이 없는 유닛일 때 통째로 숨기는 토글 대상이다.</summary>
        [SerializeField] private GameObject skillSection;
        /// <summary>선택 유닛 스킬의 아이콘.</summary>
        [SerializeField] private Image skillIconImage;
        /// <summary>선택 유닛 스킬의 이름.</summary>
        [SerializeField] private TMP_Text skillNameText;
        /// <summary>선택 유닛 스킬의 설명(한 줄 지향).</summary>
        [SerializeField] private TMP_Text skillDescriptionText;

        [Header("Positioning")]
        [SerializeField] private float positionOffsetX = 10f;

        private readonly List<StatCell> _spawnedCells = new();

        private Camera _camera;
        private RectTransform _rectTransform;
        private Canvas _canvas;
        private RectTransform _canvasRect;
        private Unit _currentUnit;
        private int _showFrame;
        private EventBus _events;

        /// <summary>전장을 조립할 때 Awake보다 먼저 한 번 부른다.</summary>
        public void SetDependencies(EventBus events)
        {
            _events = events;
        }

        // 상단 그리드에 표시할 스탯 (목업 기준)
        private static readonly UnitStatKind[] MainStats =
        {
            UnitStatKind.MaxHealth,
            UnitStatKind.Attack,
            UnitStatKind.Defense,
            UnitStatKind.AttackSpeed,
            UnitStatKind.CooldownReduction,
            UnitStatKind.AttackRange,
        };

        // 하단 그리드에 표시할 스탯
        private static readonly UnitStatKind[] SubStats =
        {
            UnitStatKind.MoveSpeed,
            UnitStatKind.CriticalChance,
            UnitStatKind.CriticalDamageMultiplier,
            UnitStatKind.DamageDealtIncrease,
        };

        private void Awake()
        {
            _camera = Camera.main;
            _rectTransform = GetComponent<RectTransform>();
            _canvas = GetComponentInParent<Canvas>();
            _canvasRect = _canvas.GetComponent<RectTransform>();

            closeButton.onClick.AddListener(Hide);
            _events.Subscribe<OnObjectSelectedEvent>(OnObjectSelected);
            _events.Subscribe<SummonedUnitFused>(OnSummonedUnitFused);
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            closeButton.onClick.RemoveListener(Hide);
            _events.Unsubscribe<OnObjectSelectedEvent>(OnObjectSelected);
            _events.Unsubscribe<SummonedUnitFused>(OnSummonedUnitFused);
        }

        private void OnObjectSelected(OnObjectSelectedEvent evt)
        {
            if (!evt.SelectedObject.TryGetComponent<Unit>(out var unit))
                return;

            if (_currentUnit == unit && gameObject.activeSelf)
            {
                Hide();
                return;
            }

            Show(unit);
        }

        public void Show(Unit unit)
        {
            _currentUnit = unit;
            _showFrame = Time.frameCount;
            gameObject.SetActive(true);

            SyncDisplay();

            var screenPos = (Vector2)_camera.WorldToScreenPoint(unit.transform.position);
            PositionAt(screenPos);
        }

        /// <summary>
        /// _currentUnit의 데이터를 읽어 UI를 동기화한다.
        /// Show 및 합성 이벤트 수신 시 호출된다.
        /// </summary>
        private void SyncDisplay()
        {
            nameText.text = _currentUnit.Definition.DisplayName;
            // 일러스트 미설정(침략자 등 아트 미확정)은 상시 케이스 — 아이콘으로 폴백해 빈 사진 슬롯을 피한다.
            // (illustrationImage는 preserveAspect로 왜곡 없이 렌더. 정식 일러스트가 채워지면 자동 승급.)
            var visuals = _currentUnit.Loadout.Unit;
            illustrationImage.sprite = visuals.Illustration != null ? visuals.Illustration : visuals.Icon;

            UpdateStars(_currentUnit.StatSheet.Star);
            UpdateReinforcement(_currentUnit.StatSheet.Reinforcement);

            BindStats(_currentUnit.StatSheet);
            BindSkill(_currentUnit.Loadout.Skill);
        }

        /// <summary>선택된 유닛의 스킬 정보를 스킬 섹션에 표시한다. SyncDisplay에서 호출된다.</summary>
        /// <param name="skill">현재 유닛의 스킬 정의. 스킬이 없는 유닛이면 null.</param>
        private void BindSkill(SkillAsset skill)
        {
            // 스킬 없는 유닛(평타 딜러·단순 침략자 등)은 정상 케이스이므로 섹션을 숨긴다.
            if (skill == null)
            {
                skillSection.SetActive(false);
            }
            else
            {
                // 아이콘 미설정도 정상 가능(선택 필드) — sprite=null이면 빈 아이콘, 이름·설명은 표시.
                skillSection.SetActive(true);
                skillIconImage.sprite = skill.Icon;
                skillNameText.text = skill.DisplayName;
                skillDescriptionText.text = skill.Description;
            }
        }

        private void OnSummonedUnitFused(SummonedUnitFused evt)
        {
            if (_currentUnit == null || !gameObject.activeSelf) return;
            if ((Unit)evt.Survivor != _currentUnit) return;

            SyncDisplay();
        }

        public void Hide()
        {
            _currentUnit = null;
            ClearCells();
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!Input.GetMouseButtonUp(0)) return;
            if (Time.frameCount == _showFrame) return;
            if (RectTransformUtility.RectangleContainsScreenPoint(_rectTransform, Input.mousePosition))
                return;

            Hide();
        }

        private void PositionAt(Vector2 screenPosition)
        {
            // 레이아웃을 즉시 재계산하여 패널 높이를 확정
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rectTransform);

            // 스크린 좌표 → Canvas 로컬 좌표 변환.
            // ScreenSpace-Camera/WorldSpace 캔버스는 렌더 카메라를, Overlay 캔버스는 null 을 넘겨야 변환이 올바르다.
            // (Overlay 에 non-null 을, Camera 에 null 을 넘기면 좌표가 폭주해 패널이 화면 밖으로 배치된다.)
            Camera eventCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvasRect, screenPosition, eventCamera, out var localPos);

            // anchor (0,0) 기준 오프셋 보정: Canvas 로컬 좌표 → 좌하단 기준 좌표
            var canvasRect = _canvasRect.rect;
            var anchorOffset = new Vector2(
                canvasRect.width * _canvasRect.pivot.x,
                canvasRect.height * _canvasRect.pivot.y);
            var pos = localPos + anchorOffset;

            // 유닛 위치 오른쪽에 배치
            pos.x += positionOffsetX;

            // 하단 잘림 보정: 패널 하단이 화면 밖이면 위로 밀어올림
            float panelHeight = _rectTransform.rect.height;
            float panelBottom = pos.y - panelHeight;
            if (panelBottom < 0f)
                pos.y = panelHeight;

            _rectTransform.anchoredPosition = pos;
        }

        private void BindStats(IUnitStats statSheet)
        {
            ClearCells();

            foreach (var kind in MainStats)
                SpawnCell(statGrid, kind, statSheet.Get(kind));

            foreach (var kind in SubStats)
                SpawnCell(subStatGrid, kind, statSheet.Get(kind));
        }

        private void SpawnCell(Transform parent, UnitStatKind kind, IUnitStat stat)
        {
            var cell = Instantiate(statCellPrefab, parent);
            cell.Bind(kind, stat);
            _spawnedCells.Add(cell);
        }

        private void ClearCells()
        {
            foreach (var cell in _spawnedCells)
            {
                if (cell != null)
                    Destroy(cell.gameObject);
            }
            _spawnedCells.Clear();
        }

        private void UpdateStars(int count)
        {
            for (int i = 0; i < starImages.Length; i++)
                starImages[i].gameObject.SetActive(i < count);
        }

        /// <summary>
        /// 강화 단계를 표시한다. 0이면 숨기고, 1 이상이면 "+N강" 형식으로 표시한다.
        /// </summary>
        private void UpdateReinforcement(int reinforcement)
        {
            if (reinforcementText == null) return;

            if (reinforcement > 0)
            {
                reinforcementText.gameObject.SetActive(true);
                reinforcementText.text = $"+{reinforcement}강";
            }
            else
            {
                reinforcementText.gameObject.SetActive(false);
            }
        }
    }
}
