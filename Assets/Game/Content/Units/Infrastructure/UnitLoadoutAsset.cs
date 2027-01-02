using System;
using Tatica.Content.Skills.Infrastructure;
using UnityEngine;

namespace Tatica.Content.Units.Infrastructure
{
    [CreateAssetMenu( menuName = "Units/UnitLoadoutAsset", fileName = "UnitLoadoutAsset", order = 0)]
    public class UnitLoadoutAsset : ScriptableObject
    {
        //TODO: enum 으로 변경
        [Header("표시 정보 (Identity)")]
        [Tooltip("로드아웃 ID")]
        [SerializeField] private int id;
        public int ID => id;
        
        [Tooltip("유닛 정의 데이터")]
        [SerializeField] private UnitAsset unit;
        public UnitAsset  Unit => unit;
        
        [Tooltip("스킬 정의 데이터")]
        [SerializeField] private SkillAsset skill;
        public SkillAsset  Skill => skill;
        
        [Tooltip("유닛 스탯 데이터")]
        [SerializeField] private UnitStatTableAsset stats;
        public UnitStatTableAsset  Stats => stats;

        [Header("성급별 소환 비용")]
        [Tooltip("성급별 마나 소비량. 인덱스 = 성급 (0성은 미사용)")]
        [SerializeField] private int[] costByStar = { 0, 1, 3, 9 };

        [Header("성급별 환원 비용")]
        [Tooltip("성급별 환원 마나. 인덱스 = 성급 (0성은 미사용). 강화 보너스는 별도 가산된다.")]
        [SerializeField] private int[] refundByStar = { 0, 1, 2, 8 };

        /// <summary>현재 입력한 성급별 비용과 환원 마나를 복사한다. 실제로 내고 돌려받을 마나는 전장 경제가 계산한다.</summary>
        public UnitPrices CreatePrices()
        {
            return new UnitPrices(costByStar, refundByStar);
        }

        /// <summary>현재 입력값을 복사한 정의를 만든다. 유닛이나 가격이 잘못됐으면 에셋 이름과 이유를 담은 예외를 던진다.</summary>
        public UnitLoadoutDefinition CreateDefinition()
        {
            if (unit == null)
            {
                throw new InvalidOperationException($"출전 구성 에셋 '{name}'에 유닛이 연결되지 않았다.");
            }

            try
            {
                return new UnitLoadoutDefinition(id, unit.CreateDefinition(), CreatePrices());
            }
            catch (ArgumentException error)
            {
                throw new InvalidOperationException($"출전 구성 에셋 '{name}'의 설정이 잘못됐다. {error.Message}", error);
            }
        }
    }
}