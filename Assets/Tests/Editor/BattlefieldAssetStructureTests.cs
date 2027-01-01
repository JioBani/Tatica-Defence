using NUnit.Framework;
using Common.Data.Battlefields;
using UnityEngine;

namespace Tests.Editor
{
    public class BattlefieldAssetStructureTests
    {
        // TC-010 (Req-157): 한 전장은 정규 라운드 목록과 엑스트라 라운드 구성을 함께 보유한다
        [Test]
        public void Test_TC010_BattlefieldAsset_HasBothNormalRoundsAndExtraRoundsConfig()
        {
            var battlefieldAsset = ScriptableObject.CreateInstance<BattlefieldAsset>();

            Assert.That(battlefieldAsset.Rounds, Is.Not.Null, "정규 라운드 목록(Rounds)이 null이어서는 안 된다");
            Assert.That(battlefieldAsset.ExtraRounds, Is.Not.Null, "엑스트라 라운드 구성(ExtraRounds)이 null이어서는 안 된다");

            Object.DestroyImmediate(battlefieldAsset);
        }

        // TC-011 (Req-166): 특수 전장에서 엑스트라 라운드를 비활성화할 수 있다
        [Test]
        public void Test_TC011_ExtraRoundConfig_CanBeDisabledForSpecialBattlefields()
        {
            var config = new ExtraRoundConfig { enabled = false };

            Assert.That(config.enabled, Is.False, "엑스트라 라운드 활성 여부를 false로 설정 가능해야 한다");
        }
    }
}
