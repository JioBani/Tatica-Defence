using System.Collections.Generic;
using NUnit.Framework;
using Tatica.Battle.Effects.Application;
using Tatica.Battle.Effects.Application.Contracts;
using Tatica.Battle.Rounds.Domain.Contracts;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Synergies;
using Tatica.Content.Units;
using Tatica.Tests.Editor.Battle.Synergies;
using Tatica.Tests.Editor.Battle.Units;
using Tests.Editor;

namespace Tatica.Tests.Editor.Summoners.Noxus
{
    /// <summary>
    /// 전쟁기계 규칙을 Unity 객체 없이 확인한다. 소환수 배치와 상태 효과 연결은 WarmongerEffectTests가 맡는다.
    /// 다른 시너지 효과도 등록된 동작 키와 FakeSynergyHost로 같은 방식으로 시험할 수 있다.
    /// </summary>
    public class WarmongerRuleTests
    {
        private const float MaxHealth = 100f;
        private const float HalfHealth = MaxHealth / 2f;
        private const float HealPercent = 0.1f;
        private const float Low = 0.1f;
        private const float High = 0.3f;
        private const float NextLow = 0.2f;
        private const float NextHigh = 0.4f;
        private const float Tolerance = 0.001f;

        private static readonly SynergyTierDefinition Tier = CreateTier(Low, High);
        private static readonly SynergyTierDefinition NextTier = CreateTier(NextLow, NextHigh);

        private FakeSynergyHost _host;
        private ISynergyEffect _effect;

        [SetUp]
        public void SetUp()
        {
            _host = new FakeSynergyHost(TestStatTables.Create((UnitStatKind.MaxHealth, MaxHealth), (UnitStatKind.Defense, 0f)));
            Assert.That(SynergyTestExtensions.CreateBehavior("Warmonger").TryCreateEffect(_host, true, out _effect), Is.True);
        }

        [TestCase(0f, High)]
        [TestCase(HalfHealth, High)]
        [TestCase(HalfHealth + 1f, Low)]
        public void Activate_HealthAroundHalf_ChoosesDefense(float damage, float expected)
        {
            _host.Owner.Sheet.TakeDamage(damage);

            _effect.Activate(Tier);

            AssertDefense(expected);
        }

        [Test]
        public void HealthChange_CrossesHalfBothWays_SwitchesAtExactHalf()
        {
            _effect.Activate(Tier);

            _host.Owner.Sheet.TakeDamage(HalfHealth);
            AssertDefense(High);

            _host.Owner.Sheet.TakeDamage(1f);
            AssertDefense(Low);

            _host.Owner.Sheet.Heal(1f);
            AssertDefense(High);
        }

        [Test]
        public void MaxHealthChange_HealthUnchanged_ReevaluatesHalf()
        {
            _host.Owner.Sheet.TakeDamage(HalfHealth - 10f);
            _effect.Activate(Tier);
            var source = new StatModifierSource();

            _host.Owner.Sheet.SetModifier(UnitStatKind.MaxHealth, source, StatModifierType.Percent, 1f);
            AssertDefense(Low);

            _host.Owner.Sheet.RemoveModifiers(source);
            AssertDefense(High);
        }

        [Test]
        public void ChangeTier_EitherSideOfHalf_ReplacesDefense()
        {
            _effect.Activate(Tier);

            _effect.ChangeTier(NextTier);
            AssertDefense(NextHigh);

            _host.Owner.Sheet.TakeDamage(HalfHealth + 1f);
            AssertDefense(NextLow);

            _effect.ChangeTier(Tier);
            AssertDefense(Low);
        }

        [Test]
        public void Deactivate_LaterChanges_LeaveNoDefenseOrHeal()
        {
            FakeSynergyUnit ally = AddHalfHealthHolder();
            _effect.Activate(Tier);

            _effect.Deactivate();
            AssertDefense(0f);

            _host.Owner.Sheet.TakeDamage(HalfHealth + 1f);
            PublishOwnerState(UnitActionState.Downed, isEntered: true);

            AssertDefense(0f);
            Assert.That(ally.Stats.Health.Value, Is.EqualTo(HalfHealth));
        }

        [Test]
        public void Activate_AfterDeactivate_ReadsCurrentHealth()
        {
            _effect.Activate(Tier);
            _effect.Deactivate();
            _host.Owner.Sheet.TakeDamage(HalfHealth + 1f);

            _effect.Activate(NextTier);

            AssertDefense(NextLow);
        }

        [Test]
        public void Downed_Entered_HealsOtherHoldersOnce()
        {
            FakeSynergyUnit first = AddHalfHealthHolder();
            FakeSynergyUnit second = AddHalfHealthHolder();
            _host.Owner.Sheet.TakeDamage(HalfHealth);
            _effect.Activate(Tier);

            PublishOwnerState(UnitActionState.Downed, isEntered: true);

            foreach (FakeSynergyUnit ally in new[] { first, second })
            {
                AssertHealed(ally);
                Assert.That(ally.Messages, Has.Count.EqualTo(1), "회복한 양을 알린다.");
            }
            Assert.That(_host.Stats.Health.Value, Is.EqualTo(HalfHealth), "자신은 회복하지 않는다.");
        }

        [TestCase(UnitActionState.Downed, false)]
        [TestCase(UnitActionState.Attack, true)]
        public void StateChange_NotEnteringDowned_DoesNotHeal(UnitActionState state, bool isEntered)
        {
            FakeSynergyUnit ally = AddHalfHealthHolder();
            _effect.Activate(Tier);

            PublishOwnerState(state, isEntered);

            Assert.That(ally.Stats.Health.Value, Is.EqualTo(HalfHealth));
        }

        /// <summary>이미 확정된 다운의 회복은 효과가 걷혀도 이어지고, 전장을 떠난 대상만 건너뛴다.</summary>
        [Test]
        public void Downed_RemovedWhileHealing_HealsRemainingHoldersOnField()
        {
            FakeSynergyUnit first = AddHalfHealthHolder();
            FakeSynergyUnit left = AddHalfHealthHolder();
            FakeSynergyUnit last = AddHalfHealthHolder();
            _effect.Activate(Tier);
            var active = new List<IEffectReaction<UnitStateChange>> { (IEffectReaction<UnitStateChange>)_effect };
            first.Stats.Health.OnChange += _ =>
            {
                active.Clear();
                _effect.Deactivate();
                left.IsOnField = false;
            };

            Publish(active, UnitActionState.Downed, isEntered: true);

            Assert.That(active, Is.Empty, "시험 전제: 첫 회복 때 효과가 걷힘");
            AssertHealed(last);
            Assert.That(left.Stats.Health.Value, Is.EqualTo(HalfHealth));
        }

        private FakeSynergyUnit AddHalfHealthHolder()
        {
            FakeSynergyUnit holder = _host.AddHolder();
            holder.Sheet.TakeDamage(HalfHealth);
            return holder;
        }

        private void PublishOwnerState(UnitActionState state, bool isEntered)
        {
            Publish(new[] { (IEffectReaction<UnitStateChange>)_effect }, state, isEntered);
        }

        private void Publish(IReadOnlyList<IEffectReaction<UnitStateChange>> reactions, UnitActionState state, bool isEntered)
        {
            new EffectReactionQueue(() => BattleAttempt.None).Publish(
                reactions, new UnitStateChange(_host.Owner.Id, state, isEntered));
        }

        private void AssertDefense(float expected)
        {
            Assert.That(_host.Stats.Defense.CurrentValue, Is.EqualTo(expected).Within(Tolerance));
        }

        private static void AssertHealed(FakeSynergyUnit unit)
        {
            Assert.That(unit.Stats.Health.Value, Is.EqualTo(HalfHealth + MaxHealth * HealPercent).Within(Tolerance));
        }

        private static SynergyTierDefinition CreateTier(float low, float high)
        {
            return new SynergyTierDefinition(new Dictionary<string, float>
            {
                ["lowDamageReduction"] = low,
                ["highDamageReduction"] = high,
                ["healPercent"] = HealPercent,
            });
        }
    }
}
