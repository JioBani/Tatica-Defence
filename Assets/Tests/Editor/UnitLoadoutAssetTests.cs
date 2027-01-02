using System.Reflection;
using NUnit.Framework;
using Tatica.Battle.Economy.Application;
using Tatica.Content.Economy;
using Tatica.Content.Units.Infrastructure;
using UnityEngine;

namespace Tests.Editor
{
    /// <summary>출전 구성에 입력한 가격이 전장 경제의 소환 비용과 환원 마나가 되는지 검사한다.</summary>
    public class UnitLoadoutAssetTests
    {
        private UnitLoadoutAsset _loadOut;
        private BattleEconomy _economy;

        [SetUp]
        public void SetUp()
        {
            _loadOut = ScriptableObject.CreateInstance<UnitLoadoutAsset>();
            // costByStar 기본값: { 0, 1, 3, 9 }
            _economy = new BattleEconomy(new ManaIncomeDefinition(new[] { 0 }, 10, 1, 3, null, null));
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_loadOut);
        }

        [Test]
        public void GetCostByStar_1성_기본비용_반환()
        {
            Assert.AreEqual(1, GetCost(1));
        }

        [Test]
        public void GetCostByStar_2성_비용_반환()
        {
            Assert.AreEqual(3, GetCost(2));
        }

        [Test]
        public void GetCostByStar_3성_비용_반환()
        {
            Assert.AreEqual(9, GetCost(3));
        }

        [Test]
        public void GetCostByStar_범위초과_1성비용_반환()
        {
            Assert.AreEqual(1, GetCost(99));
        }

        [Test]
        public void GetCostByStar_음수_1성비용_반환()
        {
            Assert.AreEqual(1, GetCost(-1));
        }

        [Test]
        public void GetCostByStar_커스텀비용_적용()
        {
            var field = typeof(UnitLoadoutAsset).GetField("costByStar", BindingFlags.NonPublic | BindingFlags.Instance);
            field.SetValue(_loadOut, new int[] { 0, 2, 6, 18 });

            Assert.AreEqual(2, GetCost(1));
            Assert.AreEqual(6, GetCost(2));
            Assert.AreEqual(18, GetCost(3));
        }

        // ── 환원 마나 ──

        [Test]
        public void GetRefundMana_1성_환원비용_반환()
        {
            Assert.AreEqual(1, GetRefund(1));
        }

        [Test]
        public void GetRefundMana_2성_환원비용_반환()
        {
            Assert.AreEqual(2, GetRefund(2));
        }

        [Test]
        public void GetRefundMana_3성_환원비용_반환()
        {
            Assert.AreEqual(8, GetRefund(3));
        }

        [Test]
        public void GetRefundMana_3성_강화포함_환원비용_반환()
        {
            Assert.AreEqual(10, GetRefund(3, 2));
        }

        [Test]
        public void GetRefundMana_범위초과_1성환원비용_반환()
        {
            Assert.AreEqual(1, GetRefund(99));
        }

        private int GetCost(int star)
        {
            return _economy.GetSummonCost(_loadOut.CreatePrices(), star);
        }

        private int GetRefund(int star, int reinforcement = 0)
        {
            return _economy.GetRefund(_loadOut.CreatePrices(), star, reinforcement);
        }
    }
}
