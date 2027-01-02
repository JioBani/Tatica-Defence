using System;
using System.Linq;
using Tatica.Content.Units;
using UnityEngine;

namespace Tatica.Content.Skills.Infrastructure
{
    /// <summary>스킬 계수의 제작 입력값. 필드 이름은 기존 에셋에 저장된 이름이다.</summary>
    [Serializable]
    public struct SkillCoefficientRecord
    {
        [Tooltip("고정 기본값")]
        [SerializeField] private float baseValue;

        [Tooltip("스탯 기반 계수 목록")]
        [SerializeField] private ScalingRecord[] scalings;

        public SkillCoefficient CreateCoefficient()
        {
            // 인스펙터에서 막 추가한 항목은 목록이 아직 null이다.
            ScalingRecord[] records = scalings ?? Array.Empty<ScalingRecord>();
            return new SkillCoefficient(baseValue, records.Select(record => record.CreateScaling()));
        }

        [Serializable]
        private struct ScalingRecord
        {
            [Tooltip("계수의 기준이 되는 스탯")]
            [SerializeField] private UnitStatKind statKind;

            [Tooltip("기준 스탯에 곱할 비율 (1.5 = 150%)")]
            [SerializeField] private float coefficient;

            public StatScaling CreateScaling()
            {
                return new StatScaling(statKind, coefficient);
            }
        }
    }
}
