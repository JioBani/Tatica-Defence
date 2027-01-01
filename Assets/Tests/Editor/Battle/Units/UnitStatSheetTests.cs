using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tatica.Battle.Units.Application;
using Tatica.Battle.Units.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;

namespace Tatica.Tests.Editor.Battle.Units
{
    /// <summary>행동이 끝난 뒤의 통지 시점, 순서와 횟수를 검사한다. 계산 규칙은 도메인 시험이 맡는다.</summary>
    public class UnitStatSheetTests
    {
        private UnitStatSheet _sheet;
        private List<string> _log;

        [SetUp]
        public void SetUp()
        {
            _sheet = new UnitStatSheet();
            _sheet.Initialize(CreateTable());
            _log = new List<string>();
        }

        [Test]
        public void Get_EveryKind_ReturnsMatchingProperty()
        {
            var expected = new Dictionary<UnitStatKind, IUnitStat>
            {
                [UnitStatKind.MaxHealth] = _sheet.MaxHealth,
                [UnitStatKind.Attack] = _sheet.Attack,
                [UnitStatKind.Defense] = _sheet.Defense,
                [UnitStatKind.AttackSpeed] = _sheet.AttackSpeed,
                [UnitStatKind.AttackRange] = _sheet.AttackRange,
                [UnitStatKind.MoveSpeed] = _sheet.MoveSpeed,
                [UnitStatKind.CriticalChance] = _sheet.CriticalChance,
                [UnitStatKind.CriticalDamageMultiplier] = _sheet.CriticalDamageMultiplier,
                [UnitStatKind.CooldownReduction] = _sheet.CooldownReduction,
                [UnitStatKind.DamageDealtIncrease] = _sheet.DamageDealtIncrease,
            };
            UnitStatKind[] kinds = Enum.GetValues(typeof(UnitStatKind)).Cast<UnitStatKind>().ToArray();

            Assert.That(expected.Keys, Is.EquivalentTo(kinds));
            Assert.That(expected.Values, Is.Unique);
            foreach (UnitStatKind kind in kinds)
            {
                Assert.That(_sheet.Get(kind), Is.SameAs(expected[kind]), kind.ToString());
            }
        }

        [Test]
        public void Get_UndefinedKind_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _sheet.Get((UnitStatKind)2));
        }

        [Test]
        public void Initialize_ReusedForAnotherUnit_NotifiesFinalValuesOnce()
        {
            _sheet.SetModifier(UnitStatKind.Attack, new StatModifierSource(), StatModifierType.Flat, 30f);
            LogChanges();

            _sheet.Initialize(CreateTable(), star: 2);

            // 수정자를 지운 중간값 50은 알리지 않는다. 성급은 초기화로 정해지므로 승급으로 알리지 않는다.
            Assert.That(_log, Is.EqualTo(new[] { "최대 체력 200", "공격력 60", "체력 200" }));
        }

        [Test]
        public void Initialize_SameValuesAgain_DoesNotNotify()
        {
            LogChanges();

            _sheet.Initialize(CreateTable());

            Assert.That(_log, Is.Empty);
        }

        [Test]
        public void UpgradeStar_Damaged_NotifiesStatsThenHealthThenGrade()
        {
            _sheet.TakeDamage(10f);
            LogChanges();

            _sheet.UpgradeStar();

            Assert.That(_log, Is.EqualTo(new[] { "최대 체력 200", "공격력 60", "체력 200", "성급 2+0" }));
        }

        [Test]
        public void Reinforce_ValuesUnchanged_StillNotifiesGrade()
        {
            _sheet.Initialize(TestStatTables.Create((UnitStatKind.MaxHealth, 100f)));
            LogChanges();

            _sheet.Reinforce(2);

            Assert.That(_log, Is.EqualTo(new[] { "성급 1+2" }));
        }

        [Test]
        public void UpgradeStar_ReadInsideFirstNotification_SeesEveryValueConfirmed()
        {
            _sheet.MaxHealth.OnChange += _ => _log.Add(
                $"공격력 {_sheet.Attack.CurrentValue}, 체력 {_sheet.Health.Value}, 성급 {_sheet.Star}");

            _sheet.UpgradeStar();

            Assert.That(_log, Is.EqualTo(new[] { "공격력 60, 체력 200, 성급 2" }));
        }

        [Test]
        public void SetModifier_MaxHealthBelowCurrent_NotifiesLimitedHealthAfterMax()
        {
            LogChanges();

            _sheet.SetModifier(UnitStatKind.MaxHealth, new StatModifierSource(), StatModifierType.Flat, -60f);

            Assert.That(_log, Is.EqualTo(new[] { "최대 체력 40", "체력 40" }));
        }

        [Test]
        public void SetModifier_SameSource_NotifiesOnlyReplacedValue()
        {
            var source = new StatModifierSource();
            _sheet.SetModifier(UnitStatKind.Attack, source, StatModifierType.Flat, 10f);
            LogChanges();

            _sheet.SetModifier(UnitStatKind.Attack, source, StatModifierType.Flat, 20f);
            _sheet.SetModifier(UnitStatKind.Attack, source, StatModifierType.Flat, 20f);

            Assert.That(_log, Is.EqualTo(new[] { "공격력 70" }));
        }

        [Test]
        public void RemoveModifiers_UnknownSource_DoesNotNotify()
        {
            _sheet.SetModifier(UnitStatKind.Attack, new StatModifierSource(), StatModifierType.Flat, 10f);
            LogChanges();

            _sheet.RemoveModifiers(new StatModifierSource());

            Assert.That(_log, Is.Empty);
            Assert.That(_sheet.Attack.CurrentValue, Is.EqualTo(60f));
        }

        [Test]
        public void HealthActions_ChangedOnly_NotifiesOncePerChange()
        {
            LogChanges();

            _sheet.RecoverFullHealth();
            _sheet.TakeDamage(0f);
            _sheet.TakeDamage(30f);
            _sheet.Heal(10f);
            _sheet.RecoverFullHealth();

            Assert.That(_log, Is.EqualTo(new[] { "체력 70", "체력 80", "체력 100" }));
        }

        [Test]
        public void TakeDamage_ListenerActsAgain_EveryListenerReceivesSameOrder()
        {
            var source = new StatModifierSource();
            _sheet.Health.OnChange += health =>
            {
                if (health < 50f)
                {
                    _sheet.SetModifier(UnitStatKind.Defense, source, StatModifierType.Flat, 0.2f);
                    _sheet.Heal(5f);
                }
            };
            LogChanges();

            _sheet.TakeDamage(60f);

            // 먼저 등록한 구독자가 다시 회복시켜도 나중 구독자는 40을 받은 뒤 45를 받는다.
            Assert.That(_log, Is.EqualTo(new[] { "체력 40", "방어력 0.2", "체력 45", "체력 50" }));
        }

        [Test]
        public void TakeDamage_ListenerThrows_NextActionStillNotifies()
        {
            Action<float> broken = _ => throw new InvalidOperationException("구독자 오류");
            _sheet.Health.OnChange += broken;
            Assert.Throws<InvalidOperationException>(() => _sheet.TakeDamage(10f));
            _sheet.Health.OnChange -= broken;
            LogChanges();

            _sheet.TakeDamage(10f);

            Assert.That(_log, Is.EqualTo(new[] { "체력 80" }));
        }

        private void LogChanges()
        {
            _sheet.MaxHealth.OnChange += value => _log.Add($"최대 체력 {value}");
            _sheet.Attack.OnChange += value => _log.Add($"공격력 {value}");
            _sheet.Defense.OnChange += value => _log.Add($"방어력 {value}");
            _sheet.Health.OnChange += value => _log.Add($"체력 {value}");
            _sheet.OnGradeChanged += grade => _log.Add($"성급 {grade.Star}+{grade.Reinforcement}");
        }

        private static UnitStatTable CreateTable()
        {
            return new UnitStatTable(new Dictionary<UnitStatKind, StarValues>
            {
                [UnitStatKind.MaxHealth] = new StarValues(new[] { 100f, 200f }, 0f),
                [UnitStatKind.Attack] = new StarValues(new[] { 50f, 60f }, 0f),
            });
        }
    }
}
