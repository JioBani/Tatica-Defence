using System.Collections.Generic;
using NUnit.Framework;
using Tatica.Battle.Economy.Application;
using Tatica.Content.Economy;

namespace Tatica.Tests.Editor.Battle.Economy
{
    /// <summary>마나 변경을 확정하는 일과 알리는 일이 나뉘어 있고, 낼 수 없는 마나를 거절하는지 검사한다.</summary>
    public class BattleEconomyTests
    {
        private BattleEconomy _economy;
        private List<string> _notices;

        [SetUp]
        public void SetUp()
        {
            _economy = new BattleEconomy(new ManaIncomeDefinition(new[] { 0, 5, 7 }, 10, 1, 3, null, null));
            _notices = new List<string>();
            _economy.ManaChanged += mana => _notices.Add($"마나 {mana}");
            _economy.NextRoundIncomeChanged += income => _notices.Add($"수입 {income}");
        }

        [Test]
        public void NextRoundIncome_BeforeFirstRound_ReturnsFirstRoundIncome()
        {
            Assert.That(_economy.NextRoundIncome, Is.EqualTo(5));
        }

        [Test]
        public void NotifyChanges_SeveralChanges_NotifiesFinalValuesOnce()
        {
            _economy.PayRoundIncome(1);
            _economy.Earn(10);
            _economy.Spend(2);
            Assert.That(_notices, Is.Empty);

            _economy.NotifyChanges();
            _economy.NotifyChanges();

            Assert.That(_notices, Is.EqualTo(new[] { "마나 13", "수입 8" }));
        }

        [Test]
        public void Spend_MoreThanBalance_ThrowsAndKeepsMana()
        {
            _economy.Earn(3);

            Assert.That(_economy.CanAfford(3), Is.True);
            Assert.That(_economy.CanAfford(4), Is.False);
            Assert.That(() => _economy.Spend(4), Throws.InvalidOperationException);
            Assert.That(_economy.Mana, Is.EqualTo(3));
        }

        [Test]
        public void Earn_Negative_Throws()
        {
            Assert.That(() => _economy.Earn(-1), Throws.InstanceOf<System.ArgumentOutOfRangeException>());
        }
    }
}
