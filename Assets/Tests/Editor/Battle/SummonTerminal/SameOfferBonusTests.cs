using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tatica.Battle.SummonTerminal.Application.Contracts;
using Tatica.Battle.Units.Application;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Units;
using Tatica.Tests.Editor.Battle.Units;

namespace Tatica.Tests.Editor.Battle.SummonTerminal
{
    /// <summary>
    /// 전용 설계 §5의 가정('판매 가능한 같은 카드가 3장이면 전장 아군의 공격력 증가')을 터미널을 고치지 않고 만들 수 있는지 검사한다.
    /// 보너스는 게임에 없는 기능이며, 터미널의 읽기 계약과 능력치 변경만 쓴다.
    /// </summary>
    public class SameOfferBonusTests
    {
        private const int A = FakeSummonTerminal.A;
        private const int B = FakeSummonTerminal.B;
        private const int C = FakeSummonTerminal.C;
        private const int D = FakeSummonTerminal.D;
        private const float BaseAttack = 10f;

        private FakeSummonTerminal _terminal;
        private List<UnitStatSheet> _deployed;
        private int _attackChanges;

        [SetUp]
        public void SetUp()
        {
            _terminal = new FakeSummonTerminal();
            _attackChanges = 0;
            _deployed = new List<UnitStatSheet> { CreateUnit() };
        }

        [Test]
        public void Acquire_ThreeSameOffersAlreadyShown_AppliesAtOnce()
        {
            _terminal.BeginMaintenance(A, A, A, B);

            CreateBonus();

            Assert.That(Attacks, Is.EqualTo(new[] { 15f }));
        }

        [Test]
        public void Summon_OtherThenSame_KeepsThenRemoves()
        {
            _terminal.BeginMaintenance(A, A, A, B);
            CreateBonus();

            _terminal.Summon(3);
            Assert.That(Attacks, Is.EqualTo(new[] { 15f }));
            Assert.That(_attackChanges, Is.EqualTo(1));

            _terminal.Summon(0);
            Assert.That(Attacks, Is.EqualTo(new[] { BaseAttack }));
        }

        [Test]
        public void Scan_StillThreeSame_KeepsWithoutReapplying()
        {
            _terminal.BeginMaintenance(A, A, A, B);
            CreateBonus();

            _terminal.Random.SetNext(C, C, C, D);
            Assert.That(_terminal.Flow.TryScan(out _), Is.True);

            Assert.That(Attacks, Is.EqualTo(new[] { 15f }));
            Assert.That(_attackChanges, Is.EqualTo(1));
        }

        [Test]
        public void BeginMaintenance_LockedOffers_DoesNotReapply()
        {
            _terminal.BeginMaintenance(A, A, A, B);
            SameOfferBonus bonus = CreateBonus();
            _terminal.Flow.TryToggleScanLock(out _);
            _terminal.Flow.EndMaintenance();
            int evaluations = bonus.EvaluationCount;

            _terminal.BeginMaintenance(C, D, C, D);

            Assert.That(Attacks, Is.EqualTo(new[] { 15f }));
            Assert.That(bonus.EvaluationCount, Is.EqualTo(evaluations));
        }

        [Test]
        public void DeploymentChanged_JoinAndLeave_UpdatesOnlyThatUnit()
        {
            _terminal.BeginMaintenance(A, A, A, B);
            SameOfferBonus bonus = CreateBonus();
            UnitStatSheet leaving = _deployed[0];
            UnitStatSheet joining = CreateUnit();

            _deployed.Add(joining);
            bonus.Evaluate();
            _deployed.Remove(leaving);
            bonus.Evaluate();

            Assert.That(leaving.Attack.CurrentValue, Is.EqualTo(BaseAttack));
            Assert.That(joining.Attack.CurrentValue, Is.EqualTo(15f));
        }

        [Test]
        public void Dispose_OneOfTwoSources_KeepsOther()
        {
            _terminal.BeginMaintenance(A, A, A, B);
            SameOfferBonus first = CreateBonus();
            CreateBonus();
            Assert.That(Attacks, Is.EqualTo(new[] { 20f }));

            first.Dispose();

            Assert.That(Attacks, Is.EqualTo(new[] { 15f }));
        }

        private IEnumerable<float> Attacks => _deployed.Select(unit => unit.Attack.CurrentValue);

        private SameOfferBonus CreateBonus()
        {
            return new SameOfferBonus(_terminal.Flow, _deployed);
        }

        private UnitStatSheet CreateUnit()
        {
            var unit = new UnitStatSheet();
            unit.Initialize(TestStatTables.Create((UnitStatKind.MaxHealth, 100f), (UnitStatKind.Attack, BaseAttack)));
            unit.Attack.OnChange += _ => _attackChanges++;
            return unit;
        }

        private sealed class SameOfferBonus : IDisposable
        {
            private readonly ISummonOffers _terminal;
            private readonly List<UnitStatSheet> _deployed;
            private readonly List<UnitStatSheet> _affected = new List<UnitStatSheet>();
            private readonly StatModifierSource _source = new StatModifierSource();

            public SameOfferBonus(ISummonOffers terminal, List<UnitStatSheet> deployed)
            {
                _terminal = terminal;
                _deployed = deployed;
                _terminal.OffersChanged += Evaluate;
                Evaluate();
            }

            public int EvaluationCount { get; private set; }

            public void Evaluate()
            {
                EvaluationCount++;
                bool isMet = _terminal.Offers.Where(offer => !offer.IsSold)
                    .GroupBy(offer => offer.UnitDefinitionId)
                    .Any(group => group.Count() >= 3);
                Apply(isMet ? _deployed : new List<UnitStatSheet>());
            }

            public void Dispose()
            {
                _terminal.OffersChanged -= Evaluate;
                Apply(new List<UnitStatSheet>());
            }

            private void Apply(List<UnitStatSheet> targets)
            {
                foreach (UnitStatSheet unit in _affected.Except(targets).ToArray())
                {
                    unit.RemoveModifiers(_source);
                    _affected.Remove(unit);
                }
                foreach (UnitStatSheet unit in targets.Except(_affected).ToArray())
                {
                    unit.SetModifier(UnitStatKind.Attack, _source, StatModifierType.Flat, 5f);
                    _affected.Add(unit);
                }
            }
        }
    }
}
