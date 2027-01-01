using NUnit.Framework;
using Tatica.Content.SummonTerminal;
using Tatica.Content.SummonTerminal.Infrastructure;
using UnityEngine;

namespace Tests.Editor
{
    /// <summary>제작 원본의 확률이 실행 코드가 읽는 표로 옮겨지는지 검사한다. 성급을 뽑는 규칙은 SummonDrawTests에서 본다.</summary>
    public class StarRateAssetTests
    {
        private StarRateAsset _asset;

        [SetUp]
        public void SetUp()
        {
            _asset = ScriptableObject.CreateInstance<StarRateAsset>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_asset);
        }

        // entries가 비어있으면 null을 반환해야 한다
        [Test]
        public void FindEntry_NoEntries_ReturnsNull()
        {
            Assert.IsFalse(Find(5).HasValue);
        }

        // 현재 레벨 이하에서 가장 가까운 entry를 반환해야 한다
        [Test]
        public void FindEntry_ReturnsClosestLowerOrEqualEntry()
        {
            // 레벨 5는 level=4 entry에 매칭
            StarRate? rate = Find(5,
                new StarRateAsset.Entry { level = 1, twoStarRate = 0.1f, threeStarRate = 0.01f },
                new StarRateAsset.Entry { level = 4, twoStarRate = 0.2f, threeStarRate = 0.05f },
                new StarRateAsset.Entry { level = 7, twoStarRate = 0.3f, threeStarRate = 0.1f });

            Assert.IsTrue(rate.HasValue);
            Assert.AreEqual(4, rate.Value.Level);
            Assert.AreEqual(0.2f, rate.Value.TwoStar);
            Assert.AreEqual(0.05f, rate.Value.ThreeStar);
        }

        // 레벨이 모든 entry보다 낮으면 null을 반환해야 한다
        [Test]
        public void FindEntry_LevelBelowAll_ReturnsNull()
        {
            StarRate? rate = Find(3, new StarRateAsset.Entry { level = 4, twoStarRate = 0.2f, threeStarRate = 0.05f });

            Assert.IsFalse(rate.HasValue);
        }

        // 정확히 일치하는 레벨의 entry를 반환해야 한다
        [Test]
        public void FindEntry_ExactMatch_ReturnsEntry()
        {
            StarRate? rate = Find(4, new StarRateAsset.Entry { level = 4, twoStarRate = 0.25f, threeStarRate = 0.05f });

            Assert.IsTrue(rate.HasValue);
            Assert.AreEqual(0.25f, rate.Value.TwoStar);
            Assert.AreEqual(0.05f, rate.Value.ThreeStar);
        }

        private StarRate? Find(int level, params StarRateAsset.Entry[] entries)
        {
            _asset.entries = entries;
            return _asset.CreateTable().Find(level);
        }
    }
}
