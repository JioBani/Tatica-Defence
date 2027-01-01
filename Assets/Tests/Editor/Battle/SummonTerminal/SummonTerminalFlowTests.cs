using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tatica.Battle.SummonTerminal.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Tests.Editor.Battle.SummonTerminal
{
    /// <summary>터미널 행동이 모두 확정된 뒤에만 알려지고, 거절되면 아무것도 바꾸지 않는지 검사한다.</summary>
    public class SummonTerminalFlowTests
    {
        private FakeSummonTerminal _terminal;

        [SetUp]
        public void SetUp()
        {
            _terminal = new FakeSummonTerminal();
        }

        [Test]
        public void BeginMaintenance_FirstRound_PaysIncomeAndScans()
        {
            _terminal.BeginMaintenance(FakeSummonTerminal.A, FakeSummonTerminal.B, FakeSummonTerminal.C, FakeSummonTerminal.D);

            Assert.That(_terminal.Economy.Mana, Is.EqualTo(10));
            Assert.That(_terminal.Flow.Offers.Select(offer => offer.UnitDefinitionId), Is.EqualTo(new[] { 1, 2, 3, 4 }));
            Assert.That(_terminal.Notices, Is.EqualTo(new[] { "이용 가능", "마나", "카드", "스캔 완료" }));
        }

        [Test]
        public void Trades_BeforeFirstMaintenance_AreRejected()
        {
            string before = _terminal.Describe();
            _terminal.Flow.TrySummon(new SummonOfferId(0, 0), out SummonFailure summon);
            _terminal.Flow.TryScan(out SummonFailure scan);
            _terminal.Flow.TryToggleScanLock(out SummonFailure toggle);
            _terminal.Flow.TryIncreaseDeploymentLimit(out SummonFailure increase);
            _terminal.Flow.TryRefund(new UnitSpawnId(1), out SummonFailure refund);

            Assert.That(_terminal.Flow.IsAvailable, Is.False);
            Assert.That(new[] { summon, scan, toggle, increase, refund },
                Is.EqualTo(Enumerable.Repeat(SummonFailure.NotInMaintenance, 5)));
            Assert.That(_terminal.Describe(), Is.EqualTo(before));
            Assert.That(_terminal.Notices, Is.Empty);
        }

        [Test]
        public void BeginMaintenance_Retry_PaysAndScansAgain()
        {
            _terminal.BeginMaintenance();
            SummonOfferId previous = _terminal.Flow.Offers[0].Id;
            _terminal.Flow.EndMaintenance();
            _terminal.Notices.Clear();

            _terminal.BeginMaintenance();

            // 10마나의 이자 1이 더 붙는다.
            Assert.That(_terminal.Economy.Mana, Is.EqualTo(21));
            Assert.That(_terminal.Flow.Offers[0].Id, Is.Not.EqualTo(previous));
            Assert.That(_terminal.Notices, Is.EqualTo(new[] { "이용 가능", "마나", "카드", "스캔 완료" }));
        }

        [Test]
        public void BeginMaintenance_Locked_KeepsOffersOnceAndUnlocks()
        {
            _terminal.BeginMaintenance();
            Assert.That(_terminal.Flow.TryToggleScanLock(out _), Is.True);
            _terminal.Flow.EndMaintenance();
            IReadOnlyList<SummonOffer> offers = _terminal.Flow.Offers;
            _terminal.Notices.Clear();

            _terminal.BeginMaintenance();

            Assert.That(_terminal.Flow.Offers, Is.SameAs(offers));
            Assert.That(_terminal.Flow.IsScanLocked, Is.False);
            Assert.That(_terminal.Notices, Is.EqualTo(new[] { "이용 가능", "마나", "잠금" }));

            _terminal.Flow.EndMaintenance();
            _terminal.BeginMaintenance();
            Assert.That(_terminal.Flow.Offers, Is.Not.SameAs(offers), "잠금은 한 번만 자동 스캔을 건너뛴다.");
        }

        [Test]
        public void TrySummon_Success_EveryNoticeSeesCommittedState()
        {
            _terminal.BeginMaintenance();
            var seen = new List<string>();
            _terminal.Economy.ManaChanged += _ => seen.Add(_terminal.Describe());
            _terminal.Units.Announced += _ => seen.Add(_terminal.Describe());
            _terminal.Flow.OffersChanged += () => seen.Add(_terminal.Describe());
            _terminal.Notices.Clear();

            Assert.That(_terminal.Summon(2), Is.True);

            Assert.That(_terminal.Economy.Mana, Is.EqualTo(9));
            Assert.That(_terminal.Units.Owned, Has.Count.EqualTo(1));
            Assert.That(_terminal.Flow.Offers.Select(offer => offer.IsSold), Is.EqualTo(new[] { false, false, true, false }));
            Assert.That(_terminal.Notices, Is.EqualTo(new[] { "마나", "소환", "카드" }), "판매는 스캔 완료로 알리지 않는다.");
            Assert.That(seen, Is.EqualTo(Enumerable.Repeat(_terminal.Describe(), 3)));
        }

        [TestCase(SummonFailure.NotInMaintenance)]
        [TestCase(SummonFailure.StaleOffer)]
        [TestCase(SummonFailure.AlreadySold)]
        [TestCase(SummonFailure.NotEnoughMana)]
        [TestCase(SummonFailure.BenchFull)]
        public void TrySummon_Rejected_ChangesNothing(SummonFailure expected)
        {
            _terminal.BeginMaintenance();
            SummonOfferId id = _terminal.Flow.Offers[0].Id;
            switch (expected)
            {
                case SummonFailure.NotInMaintenance:
                    _terminal.Flow.EndMaintenance();
                    break;
                case SummonFailure.StaleOffer:
                    Assert.That(_terminal.Flow.TryScan(out _), Is.True);
                    break;
                case SummonFailure.AlreadySold:
                    Assert.That(_terminal.Summon(0), Is.True);
                    break;
                case SummonFailure.NotEnoughMana:
                    _terminal.Economy.Spend(_terminal.Economy.Mana);
                    break;
                case SummonFailure.BenchFull:
                    _terminal.Units.BenchSize = 0;
                    break;
            }
            string before = _terminal.Describe();
            _terminal.Notices.Clear();
            bool isPrepared = false;
            _terminal.Units.Preparing = () => isPrepared = true;

            bool isSummoned = _terminal.Flow.TrySummon(id, out SummonFailure failure);

            Assert.That(isSummoned, Is.False);
            Assert.That(failure, Is.EqualTo(expected));
            Assert.That(_terminal.Describe(), Is.EqualTo(before));
            Assert.That(_terminal.Notices, Is.Empty);
            Assert.That(isPrepared, Is.False, "거절할 소환을 만들 필요가 없다.");
        }

        [TestCase(-1)]
        [TestCase(4)]
        public void TrySummon_SlotOutsideTerminal_IsRejected(int slotIndex)
        {
            _terminal.BeginMaintenance();

            _terminal.Flow.TrySummon(new SummonOfferId(1, slotIndex), out SummonFailure failure);

            Assert.That(failure, Is.EqualTo(SummonFailure.StaleOffer));
        }

        [Test]
        public void TrySummon_CreationFails_ChangesNothingAndCanRetry()
        {
            _terminal.BeginMaintenance();
            string before = _terminal.Describe();
            _terminal.Notices.Clear();
            _terminal.Units.Preparing = () => throw new InvalidOperationException("생성 실패");

            Assert.That(() => _terminal.Summon(0), Throws.InvalidOperationException.With.Message.EqualTo("생성 실패"));
            Assert.That(_terminal.Describe(), Is.EqualTo(before));
            Assert.That(_terminal.Notices, Is.Empty);

            _terminal.Units.Preparing = null;
            Assert.That(_terminal.Summon(0), Is.True);
        }

        [Test]
        public void TrySummon_MaintenanceEndsDuringCreation_DiscardsUnit()
        {
            _terminal.BeginMaintenance();
            string before = _terminal.Describe();
            _terminal.Notices.Clear();
            _terminal.Units.Preparing = () => _terminal.Flow.EndMaintenance();

            bool isSummoned = _terminal.Flow.TrySummon(_terminal.Flow.Offers[0].Id, out SummonFailure failure);

            Assert.That(isSummoned, Is.False);
            Assert.That(failure, Is.EqualTo(SummonFailure.NotInMaintenance));
            Assert.That(_terminal.Units.DiscardedCount, Is.EqualTo(1));
            Assert.That(_terminal.Describe(), Is.EqualTo(before));
            Assert.That(_terminal.Notices, Is.EqualTo(new[] { "이용 가능" }));
        }

        [Test]
        public void Trades_RequestedFromNotice_AreRejected()
        {
            _terminal.BeginMaintenance();
            var failures = new List<SummonFailure>();
            _terminal.Units.Announced += _ =>
            {
                string before = _terminal.Describe();
                _terminal.Flow.TrySummon(_terminal.Flow.Offers[1].Id, out SummonFailure summon);
                _terminal.Flow.TryScan(out SummonFailure scan);
                _terminal.Flow.TryToggleScanLock(out SummonFailure toggle);
                _terminal.Flow.TryIncreaseDeploymentLimit(out SummonFailure increase);
                _terminal.Flow.TryRefund(_terminal.Units.Owned[0], out SummonFailure refund);
                failures.AddRange(new[] { summon, scan, toggle, increase, refund });
                Assert.That(_terminal.Describe(), Is.EqualTo(before));
            };

            Assert.That(_terminal.Summon(0), Is.True);

            Assert.That(failures, Is.EqualTo(Enumerable.Repeat(SummonFailure.TradeInProgress, 5)));
            Assert.That(_terminal.Flow.TryScan(out _), Is.True, "알림이 끝나면 다시 거래할 수 있다.");
        }

        [Test]
        public void EndMaintenance_FromNotice_AppliesAtOnceAndNotifiesLast()
        {
            _terminal.BeginMaintenance();
            _terminal.Units.Announced += _ => _terminal.Flow.EndMaintenance();
            _terminal.Notices.Clear();

            Assert.That(_terminal.Summon(0), Is.True);

            Assert.That(_terminal.Flow.IsAvailable, Is.False);
            Assert.That(_terminal.Notices, Is.EqualTo(new[] { "마나", "소환", "카드", "이용 가능" }));
        }

        [Test]
        public void Notice_SubscriberThrows_SendsRestAndRethrows()
        {
            _terminal.BeginMaintenance();
            _terminal.Notices.Clear();
            Action<string> fail = _ => throw new InvalidOperationException("구독자 실패");
            _terminal.Units.Announced += fail;

            Assert.That(() => _terminal.Summon(0), Throws.InvalidOperationException.With.Message.EqualTo("구독자 실패"));

            Assert.That(_terminal.Notices, Is.EqualTo(new[] { "마나", "소환", "카드" }));
            _terminal.Units.Announced -= fail;
            Assert.That(_terminal.Summon(1), Is.True);
        }

        [Test]
        public void TryScan_Affordable_PaysAndKeepsLock()
        {
            _terminal.BeginMaintenance();
            _terminal.Flow.TryToggleScanLock(out _);
            _terminal.Notices.Clear();

            Assert.That(_terminal.Flow.TryScan(out _), Is.True);

            Assert.That(_terminal.Economy.Mana, Is.EqualTo(8));
            Assert.That(_terminal.Flow.IsScanLocked, Is.True);
            Assert.That(_terminal.Notices, Is.EqualTo(new[] { "마나", "카드", "스캔 완료" }));
        }

        [Test]
        public void TryScan_NotEnoughMana_ChangesNothing()
        {
            _terminal.BeginMaintenance();
            _terminal.Economy.Spend(9);
            string before = _terminal.Describe();
            _terminal.Notices.Clear();

            Assert.That(_terminal.Flow.TryScan(out SummonFailure failure), Is.False);

            Assert.That(failure, Is.EqualTo(SummonFailure.NotEnoughMana));
            Assert.That(_terminal.Describe(), Is.EqualTo(before));
            Assert.That(_terminal.Notices, Is.Empty);
        }

        [Test]
        public void TryIncreaseDeploymentLimit_UntilMax_FollowsTableThenRejects()
        {
            _terminal.BeginMaintenance();
            _terminal.Notices.Clear();

            Assert.That(_terminal.Flow.TryIncreaseDeploymentLimit(out _), Is.True);
            Assert.That(_terminal.Flow.DeploymentLimit, Is.EqualTo(4));
            Assert.That(_terminal.Flow.DeploymentLimitCost, Is.EqualTo(6));
            Assert.That(_terminal.Flow.StarRate.Value.TwoStar, Is.EqualTo(1f));
            Assert.That(_terminal.Economy.Mana, Is.EqualTo(6));
            Assert.That(_terminal.Notices, Is.EqualTo(new[] { "마나", "배치 상한" }));

            Assert.That(_terminal.Flow.TryIncreaseDeploymentLimit(out _), Is.True);
            Assert.That(_terminal.Flow.IsMaxDeploymentLimit, Is.True);
            Assert.That(_terminal.Flow.DeploymentLimitCost, Is.Zero);

            _terminal.Economy.Earn(100);
            Assert.That(_terminal.Flow.TryIncreaseDeploymentLimit(out SummonFailure failure), Is.False);
            Assert.That(failure, Is.EqualTo(SummonFailure.MaxDeploymentLimit));
            Assert.That(_terminal.Economy.Mana, Is.EqualTo(100));
        }

        [Test]
        public void TryRefund_OwnedUnit_PaysPriceBeforeReleaseOnce()
        {
            _terminal.BeginMaintenance();
            _terminal.Summon(0);
            UnitSpawnId unit = _terminal.Units.Owned[0];
            _terminal.Units.Star = 3;
            _terminal.Units.Reinforcement = 2;
            _terminal.Notices.Clear();

            Assert.That(_terminal.Flow.TryRefund(unit, out _), Is.True);

            Assert.That(_terminal.Economy.Mana, Is.EqualTo(19));
            Assert.That(_terminal.Notices, Is.EqualTo(new[] { "제거", "마나" }));

            _terminal.Notices.Clear();
            Assert.That(_terminal.Flow.TryRefund(unit, out SummonFailure failure), Is.False);
            Assert.That(failure, Is.EqualTo(SummonFailure.UnitNotFound));
            Assert.That(_terminal.Economy.Mana, Is.EqualTo(19));
            Assert.That(_terminal.Notices, Is.Empty);
        }

        [Test]
        public void TryRefund_OutsideMaintenance_ChangesNothing()
        {
            _terminal.BeginMaintenance();
            _terminal.Summon(0);
            _terminal.Flow.EndMaintenance();
            string before = _terminal.Describe();
            _terminal.Notices.Clear();

            Assert.That(_terminal.Flow.TryRefund(_terminal.Units.Owned[0], out SummonFailure failure), Is.False);

            Assert.That(failure, Is.EqualTo(SummonFailure.NotInMaintenance));
            Assert.That(_terminal.Describe(), Is.EqualTo(before));
            Assert.That(_terminal.Notices, Is.Empty);
        }

        [Test]
        public void TryRefund_Success_EveryNoticeSeesCommittedState()
        {
            _terminal.BeginMaintenance();
            _terminal.Summon(0);
            UnitSpawnId unit = _terminal.Units.Owned[0];
            var seen = new List<string>();
            _terminal.Economy.ManaChanged += _ => seen.Add(_terminal.Describe());
            _terminal.Units.Announced += _ => seen.Add(_terminal.Describe());

            Assert.That(_terminal.Flow.TryRefund(unit, out _), Is.True);

            Assert.That(_terminal.Units.Owned, Is.Empty);
            Assert.That(seen, Is.EqualTo(Enumerable.Repeat(_terminal.Describe(), 2)));
        }
    }
}
