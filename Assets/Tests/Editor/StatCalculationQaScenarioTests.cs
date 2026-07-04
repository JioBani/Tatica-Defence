// ─────────────────────────────────────────────
// StatCalculationQaScenarioTests: Task-4(SubFeature-2 데미지 계산) 요구사항 QA 시나리오.
// 스탯 누적 합연산 통일(Req-20·Req-23 / DoD-S1·DoD-S2)을 "실제 프로덕션 스탯 클래스 +
// 실제 능력치 메타데이터(UnitStatMetadataCatalog)"로 구동해 요구사항 수준에서 검증한다.
//
// UnitStatTests(단위)와의 차이: 저 테스트는 클램프·정수화가 없는 합성 메타로 계산식만 격리한다.
// 본 QA 는 전장에서 실제로 쓰이는 공격력(정수·상한 무제한)·방어력(비율·95% 상한) 메타를 주입해,
// 합연산 순서 + 단위/범위 강제까지 묶어 요구사항 충족을 확인한다.
// (QaApi 라이브 경로는 GetUnitStats 미구현 + 전장 수동 진입 제약으로 대체 불가하여 EditMode 로 실 로직을 구동.)
// ─────────────────────────────────────────────
using Common.Data.Units.UnitStatsByLevel;
using NUnit.Framework;
using Scenes.Battle.Feature.Units.UnitStats;

namespace Tests.Editor
{
    public class StatCalculationQaScenarioTests
    {
        private readonly UnitStatMetadataCatalog _catalog = new();

        /// <summary>능력치 종류의 실제 메타데이터로 UnitStat 을 만든다(전장과 동일한 단위·범위 강제).</summary>
        private UnitStat MakeRealStat(UnitStatKind kind, float baseValue)
        {
            var stat = new UnitStat(_catalog.Get(kind));
            stat.SetBaseValue(baseValue);
            return stat;
        }

        // ── DoD-S1 / Req-23 : 공격력(정수) 합연산 순서 = (기본값 + 고정값 합) × (1 + 비율 합) ──

        /// <summary>공격력에 고정값·비율 수정자가 함께 붙을 때 Req-23 순서로 산정되는지 검증한다.</summary>
        [Test]
        public void Attack_FlatThenPercent_FollowsReq23Order()
        {
            var attack = MakeRealStat(UnitStatKind.Attack, 100f);
            attack.AddModifier(new StatModifier("item", StatModifierType.Flat, 20f));
            attack.AddModifier(new StatModifier("buff", StatModifierType.Percent, 0.3f));

            // Req-23: (100 + 20) × (1 + 0.3) = 156. (구식 오순서 100 × 1.3 + 20 = 150 이 아님)
            Assert.AreEqual(156f, attack.CurrentValue, 0.01f);
            Assert.AreNotEqual(150f, attack.CurrentValue);
        }

        /// <summary>여러 출처의 고정값·비율 수정자가 부호대로 합산되어 한 번에 반영되는지 검증한다.</summary>
        [Test]
        public void Attack_MultiSourceSignedSum_FollowsReq23()
        {
            var attack = MakeRealStat(UnitStatKind.Attack, 200f);
            attack.AddModifier(new StatModifier("synergy", StatModifierType.Flat, 30f));
            attack.AddModifier(new StatModifier("debuff", StatModifierType.Flat, -10f));
            attack.AddModifier(new StatModifier("synergy", StatModifierType.Percent, 0.2f));
            attack.AddModifier(new StatModifier("aura", StatModifierType.Percent, 0.1f));
            attack.AddModifier(new StatModifier("curse", StatModifierType.Percent, -0.05f));

            // 고정값 합 = +20, 비율 합 = +0.25 → (200 + 20) × 1.25 = 275
            Assert.AreEqual(275f, attack.CurrentValue, 0.01f);
        }

        /// <summary>정수 단위 능력치(공격력)의 최종값이 반올림되어 정수로 강제되는지 검증한다.</summary>
        [Test]
        public void Attack_IntegerUnit_RoundsFinalValue()
        {
            var attack = MakeRealStat(UnitStatKind.Attack, 10f);
            attack.AddModifier(new StatModifier("buff", StatModifierType.Percent, 0.15f));

            // (10 + 0) × 1.15 = 11.5 → 정수화(Round) → 12
            Assert.AreEqual(12f, attack.CurrentValue);
        }

        // ── DoD-S2 / Req-20 : 방어력(비율) 합연산 누적 + 95% 상한 ──

        /// <summary>여러 출처의 방어력 고정값 수정자가 합산되어 누적되는지 검증한다(증감분리 곱연산 아님).</summary>
        [Test]
        public void Defense_MultiSourceModifiers_SumAdditively()
        {
            var defense = MakeRealStat(UnitStatKind.Defense, 0.2f);
            defense.AddModifier(new StatModifier("synergyA", StatModifierType.Flat, 0.3f));
            defense.AddModifier(new StatModifier("synergyB", StatModifierType.Flat, 0.1f));

            // 여러 출처 방어력 합산: 0.2 + 0.3 + 0.1 = 0.6 (상한 미만이라 클램프 없음)
            Assert.AreEqual(0.6f, defense.CurrentValue, 0.0001f);
        }

        /// <summary>방어력 누적이 95% 상한으로 클램프되어 피해를 완전히 0으로 만들 수 없는지 검증한다.</summary>
        [Test]
        public void Defense_AccumulationClampedTo95Percent_CannotFullyBlock()
        {
            var defense = MakeRealStat(UnitStatKind.Defense, 0.2f);
            defense.AddModifier(new StatModifier("synergyA", StatModifierType.Flat, 0.4f));
            defense.AddModifier(new StatModifier("synergyB", StatModifierType.Flat, 0.5f));

            // 합 = 1.1 이지만 95% 상한으로 클램프 → 0.95. 100% 완전 차단은 불가.
            Assert.AreEqual(0.95f, defense.CurrentValue, 0.0001f);
            Assert.Less(defense.CurrentValue, 1.0f);
        }

        /// <summary>방어력 감소(음수) 수정자가 부호대로 합산되어 반영되는지 검증한다.</summary>
        [Test]
        public void Defense_NegativeModifier_SignedSum()
        {
            var defense = MakeRealStat(UnitStatKind.Defense, 0.5f);
            defense.AddModifier(new StatModifier("armorBreak", StatModifierType.Flat, -0.2f));

            // 0.5 + (-0.2) = 0.3
            Assert.AreEqual(0.3f, defense.CurrentValue, 0.0001f);
        }
    }
}
