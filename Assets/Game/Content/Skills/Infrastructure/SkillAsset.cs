using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tatica.Content.Skills.Infrastructure
{
    /// <summary>스킬의 제작 원본. 스킬마다 상속해 자기 정의로 변환한다. 실행 코드는 CreateDefinition으로 만든 정의를 읽는다.</summary>
    public abstract class SkillAsset : ScriptableObject
    {
        [Header("표시 정보 (Identity)")]
        [Tooltip("스킬 ID")]
        [SerializeField] private int id;

        [Tooltip("스킬 이름")]
        [SerializeField] private string displayName;
        public string DisplayName => displayName;

        [Tooltip("스킬 설명")]
        [SerializeField] private string description;
        public string Description => description;

        [Tooltip("스킬 쿨타임")]
        [SerializeField] private float coolTime;

        [Tooltip("아이콘")]
        [SerializeField] private Sprite icon;
        public Sprite Icon => icon;

        [Header("스킬 계수")]
        [SerializeField] private SkillCoefficientMap coefficients = new();

        /// <summary>현재 입력값을 복사한 정의를 만든다. 입력이 잘못됐으면 에셋 이름과 이유를 담은 예외를 던진다.</summary>
        public SkillDefinition CreateDefinition()
        {
            try
            {
                return CreateDefinition(id, displayName, coolTime, CreateCoefficients());
            }
            catch (ArgumentException error)
            {
                throw new InvalidOperationException($"스킬 에셋 '{name}'(ID {id})의 설정이 잘못됐다. {error.Message}", error);
            }
        }

        /// <summary>전용 설정을 더해 이 스킬의 정의를 만든다. 입력이 잘못됐으면 ArgumentException을 던진다.</summary>
        protected abstract SkillDefinition CreateDefinition(
            int id, string displayName, float coolTimeSeconds, IReadOnlyDictionary<string, SkillCoefficient> coefficients);

        private Dictionary<string, SkillCoefficient> CreateCoefficients()
        {
            var created = new Dictionary<string, SkillCoefficient>(coefficients.Count);
            foreach (KeyValuePair<string, SkillCoefficientRecord> entry in coefficients)
            {
                created.Add(entry.Key, entry.Value.CreateCoefficient());
            }
            return created;
        }
    }
}
