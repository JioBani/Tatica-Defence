using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Scenes.Battle.Feature.Ui.StatInfoPanel;
using Tatica.Content.Skills;
using Tatica.Content.Skills.Infrastructure;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Tests.Editor
{
    /// <summary>
    /// Task-19 그룹 A (DoD-S3) 요구사항 테스트.
    /// StatInfoPanel.BindSkill의 관찰 가능한 출력(섹션 활성 여부·텍스트·스프라이트)을 격리 검증한다.
    /// DoD-S1·S2는 기존 파이프라인 재사용(신규 코드 없음) — 씬 의존 클릭 상호작용이므로 QA 이관.
    /// </summary>
    public class StatInfoPanelSkillBindingTests
    {
        private readonly List<Object> _spawned = new List<Object>();

        private StatInfoPanel _panel;
        private GameObject _skillSectionGo;
        private Image _skillIconImage;
        private TextMeshProUGUI _skillNameText;
        private TextMeshProUGUI _skillDescriptionText;

        [SetUp]
        public void SetUp()
        {
            var panelGo = new GameObject("StatInfoPanel(Test)");
            panelGo.SetActive(false);
            _panel = panelGo.AddComponent<StatInfoPanel>();
            _spawned.Add(panelGo);

            _skillSectionGo = new GameObject("SkillSection");
            _spawned.Add(_skillSectionGo);

            var iconGo = new GameObject("SkillIcon");
            _skillIconImage = iconGo.AddComponent<Image>();
            _spawned.Add(iconGo);

            var nameGo = new GameObject("SkillName");
            _skillNameText = nameGo.AddComponent<TextMeshProUGUI>();
            _spawned.Add(nameGo);

            var descGo = new GameObject("SkillDesc");
            _skillDescriptionText = descGo.AddComponent<TextMeshProUGUI>();
            _spawned.Add(descGo);

            SetPrivateField(_panel, "skillSection", _skillSectionGo);
            SetPrivateField(_panel, "skillIconImage", _skillIconImage);
            SetPrivateField(_panel, "skillNameText", (TMP_Text)_skillNameText);
            SetPrivateField(_panel, "skillDescriptionText", (TMP_Text)_skillDescriptionText);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _spawned)
            {
                if (obj != null)
                {
                    Object.DestroyImmediate(obj);
                }
            }
            _spawned.Clear();
        }

        // DoD-S3: 무스킬(null) 유닛은 스킬 섹션을 숨긴다.
        [Test]
        public void Test_TC101_BindSkill_NullSkill_HidesSkillSection()
        {
            _skillSectionGo.SetActive(true);

            InvokeBindSkill(null);

            Assert.That(_skillSectionGo.activeSelf, Is.False,
                "스킬 정의가 null인 유닛은 스킬 섹션을 숨겨야 한다(무스킬은 정상 케이스).");
        }

        // DoD-S3: 스킬이 있는 유닛은 스킬 섹션을 표시한다.
        [Test]
        public void Test_TC102_BindSkill_WithSkill_ShowsSkillSection()
        {
            _skillSectionGo.SetActive(false);
            SkillAsset skill = CreateSkill("화염구", "화염 피해", null);

            InvokeBindSkill(skill);

            Assert.That(_skillSectionGo.activeSelf, Is.True,
                "스킬 정의가 있는 유닛은 스킬 섹션을 표시해야 한다.");
        }

        // DoD-S3: 스킬이 있는 유닛은 스킬 이름을 표시한다.
        [Test]
        public void Test_TC103_BindSkill_WithSkill_ShowsSkillName()
        {
            string skillName = "화염구";
            SkillAsset skill = CreateSkill(skillName, "화염 피해", null);

            InvokeBindSkill(skill);

            Assert.That(_skillNameText.text, Is.EqualTo(skillName),
                "스킬 섹션에 스킬 이름이 표시되어야 한다.");
        }

        // DoD-S3: 스킬이 있는 유닛은 스킬 설명을 표시한다.
        [Test]
        public void Test_TC104_BindSkill_WithSkill_ShowsSkillDescription()
        {
            string skillDescription = "전방 적에게 화염 피해를 입힌다.";
            SkillAsset skill = CreateSkill("화염구", skillDescription, null);

            InvokeBindSkill(skill);

            Assert.That(_skillDescriptionText.text, Is.EqualTo(skillDescription),
                "스킬 섹션에 스킬 설명이 표시되어야 한다.");
        }

        // DoD-S3: 스킬 아이콘이 있으면 아이콘 이미지 슬롯에 표시한다.
        [Test]
        public void Test_TC105_BindSkill_WithSkillIcon_SetsIconSprite()
        {
            Sprite icon = CreateSprite();
            SkillAsset skill = CreateSkill("화염구", "화염 피해", icon);

            InvokeBindSkill(skill);

            Assert.That(_skillIconImage.sprite, Is.SameAs(icon),
                "스킬 아이콘이 있으면 아이콘 이미지 슬롯에 해당 스프라이트가 표시되어야 한다.");
        }

        // DoD-S3 예외 처리: 스킬 아이콘이 null(미할당)이어도 스킬 섹션은 표시하고 아이콘 슬롯은 비운다.
        [Test]
        public void Test_TC106_BindSkill_WithSkillButNullIcon_ShowsSectionAndLeavesIconEmpty()
        {
            _skillSectionGo.SetActive(false);
            SkillAsset skill = CreateSkill("화염구", "화염 피해", null);

            InvokeBindSkill(skill);

            Assert.That(_skillSectionGo.activeSelf, Is.True,
                "아이콘이 미설정이어도 스킬이 있으면 스킬 섹션은 표시해야 한다.");
            Assert.That(_skillIconImage.sprite, Is.Null,
                "아이콘이 미할당이면 아이콘 이미지 슬롯은 null(빈 상태)이어야 한다.");
        }

        // ── helpers ──

        private void InvokeBindSkill(SkillAsset skill)
        {
            MethodInfo method = typeof(StatInfoPanel).GetMethod(
                "BindSkill", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null,
                "StatInfoPanel.BindSkill(SkillAsset) 메서드를 찾지 못했다. 메서드명이 변경됐을 수 있다.");
            method.Invoke(_panel, new object[] { skill });
        }

        private SkillAsset CreateSkill(string displayName, string description, Sprite icon)
        {
            var skillAsset = ScriptableObject.CreateInstance<FakeSkillAsset>();
            SetPrivateField(skillAsset, "displayName", displayName, typeof(SkillAsset));
            SetPrivateField(skillAsset, "description", description, typeof(SkillAsset));
            SetPrivateField(skillAsset, "icon", icon, typeof(SkillAsset));
            _spawned.Add(skillAsset);
            return skillAsset;
        }

        private Sprite CreateSprite()
        {
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
            _spawned.Add(sprite);
            return sprite;
        }

        private static void SetPrivateField(
            object target, string fieldName, object value, System.Type declaringType = null)
        {
            System.Type type = declaringType ?? target.GetType();
            FieldInfo field = type.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(field, Is.Not.Null,
                $"리플렉션 픽스처: {type.Name}.{fieldName} 필드를 찾지 못했다. " +
                "필드 명명이 변경됐을 수 있다 — 본 단위 픽스처 컨벤션과 함께 검토 필요.");
            field.SetValue(target, value);
        }

        /// <summary>표시 정보만 쓰는 시험용 에셋. 실행 정의는 만들지 않는다.</summary>
        private sealed class FakeSkillAsset : SkillAsset
        {
            protected override SkillDefinition CreateDefinition(
                int id, string displayName, float coolTimeSeconds, IReadOnlyDictionary<string, SkillCoefficient> coefficients)
            {
                throw new System.NotSupportedException();
            }
        }
    }
}
