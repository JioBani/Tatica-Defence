using System;
using System.Collections.Generic;
using Tatica.Content.Infrastructure;
using UnityEngine;
using UnityEngine.Serialization;

namespace Tatica.Content.Units.Infrastructure
{
    /// <summary>성급별 능력치의 제작 원본. 실행 코드는 CreateTable로 만든 정의를 읽는다.</summary>
    [CreateAssetMenu(fileName = "UnitStatTableAsset",
                     menuName = "Game/Unit/Unit Stats By Star Level", order = 0)]
    public class UnitStatTableAsset : ScriptableObject
    {
        [Header("기본 능력치 (별 단계별)")]
        [InspectorHint("체력", InspectorHintPlacement.Right, 100)]
        [SerializeField] private StarStatRecord maxHealth;

        // 물리와 마법으로 나뉘어 있던 때의 물리 수치를 이어받는다.
        [InspectorHint("공격력", InspectorHintPlacement.Right, 100)]
        [FormerlySerializedAs("physicalAttack")]
        [SerializeField] private StarStatRecord attack;

        [InspectorHint("방어력", InspectorHintPlacement.Right, 100)]
        [FormerlySerializedAs("physicalDefense")]
        [SerializeField] private StarStatRecord defense;

        [InspectorHint("공격속도", InspectorHintPlacement.Right, 100)]
        [FormerlySerializedAs("attackSpeedAPS")]
        [SerializeField] private StarStatRecord attackSpeed;

        [InspectorHint("사거리", InspectorHintPlacement.Right, 100)]
        [FormerlySerializedAs("attackRangeTiles")]
        [SerializeField] private StarStatRecord attackRange;

        [InspectorHint("이동속도", InspectorHintPlacement.Right, 100)]
        [FormerlySerializedAs("moveSpeedTilesPerSec")]
        [SerializeField] private StarStatRecord moveSpeed;

        [Header("치명/쿨감/피해증가 (비율은 0~1 권장)")]
        [InspectorHint("치명타 확률(%)", InspectorHintPlacement.Right, 100)]
        [SerializeField] private StarStatRecord criticalChance;

        [InspectorHint("치명타 피해 배수", InspectorHintPlacement.Right, 100)]
        [SerializeField] private StarStatRecord criticalDamageMultiplier;

        [InspectorHint("스킬 쿨타임 감소", InspectorHintPlacement.Right, 100)]
        [SerializeField] private StarStatRecord cooldownReduction;

        [InspectorHint("입히는 피해 증가", InspectorHintPlacement.Right, 100)]
        [SerializeField] private StarStatRecord damageDealtIncrease;

        /// <summary>현재 입력값을 복사한 정의를 만든다. 입력하지 않은 능력치는 정의에 넣지 않는다.</summary>
        public UnitStatTable CreateTable()
        {
            var values = new Dictionary<UnitStatKind, StarValues>();
            Add(UnitStatKind.MaxHealth, maxHealth);
            Add(UnitStatKind.Attack, attack);
            Add(UnitStatKind.Defense, defense);
            Add(UnitStatKind.AttackSpeed, attackSpeed);
            Add(UnitStatKind.AttackRange, attackRange);
            Add(UnitStatKind.MoveSpeed, moveSpeed);
            Add(UnitStatKind.CriticalChance, criticalChance);
            Add(UnitStatKind.CriticalDamageMultiplier, criticalDamageMultiplier);
            Add(UnitStatKind.CooldownReduction, cooldownReduction);
            Add(UnitStatKind.DamageDealtIncrease, damageDealtIncrease);
            return new UnitStatTable(values);

            void Add(UnitStatKind kind, StarStatRecord record)
            {
                if (record.HasAnyValue)
                {
                    values.Add(kind, record.CreateValues());
                }
            }
        }

        [Serializable]
        private struct StarStatRecord
        {
            [Tooltip("1성부터 순서대로 입력하는 값 리스트 (예: 1~3성 값)")]
            [SerializeField] private List<float> baseValuesByStar;

            [Tooltip("기록된 마지막 별 이후(예: 3성 초과) 매 성마다 더해질 고정 증가치")]
            [SerializeField] private float additionalPerExtraStar;

            public bool HasAnyValue => baseValuesByStar != null && baseValuesByStar.Count > 0;

            public StarValues CreateValues()
            {
                return new StarValues(baseValuesByStar, additionalPerExtraStar);
            }
        }
    }
}
