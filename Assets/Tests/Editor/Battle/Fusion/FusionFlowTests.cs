using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tatica.Battle.Fusion.Application;
using Tatica.Battle.Fusion.Application.Contracts;
using Tatica.Battle.Fusion.Domain.Contracts;
using Tatica.Battle.Units.Domain.Contracts;

namespace Tatica.Tests.Editor.Battle.Fusion
{
    /// <summary>재료를 모두 뺀 뒤 대상을 올리고, 그 다음에 알리는 순서를 검사한다.</summary>
    public class FusionFlowTests : IFusionUnits
    {
        private const int Definition = 7;

        private readonly Dictionary<UnitSpawnId, int> _stars = new Dictionary<UnitSpawnId, int>();
        private readonly List<string> _log = new List<string>();

        private FusionFlow _flow;
        private Action<string> _onLog;
        private int _lastId;

        [SetUp]
        public void SetUp()
        {
            _stars.Clear();
            _log.Clear();
            _onLog = null;
            _lastId = 0;
            _flow = new FusionFlow(this);
        }

        // 먼저 보유한 소환수가 위치도 앞선다.
        public IReadOnlyList<FusionCandidate> GetCandidates()
        {
            return _stars.OrderBy(unit => unit.Key)
                .Select((unit, order) => new FusionCandidate(unit.Key, Definition, unit.Value, order))
                .ToArray();
        }

        public Action Release(UnitSpawnId unit)
        {
            Assert.That(_stars.Remove(unit), Is.True, "재료는 한 번만 빼야 한다.");
            Log($"제거 {unit}");
            return () => Log($"제거 알림 {unit}");
        }

        public Action UpgradeStar(UnitSpawnId unit)
        {
            _stars[unit]++;
            Log($"승급 {unit}");
            return () => Log($"승급 알림 {unit}");
        }

        public Action Reinforce(UnitSpawnId unit, int amount)
        {
            Log($"강화 {unit} +{amount}");
            return () => Log($"강화 알림 {unit}");
        }

        public void NotifyBlocked(UnitSpawnId unit)
        {
            Log($"불가 알림 {unit}");
        }

        [Test]
        public void HandleSummoned_ThreeSame_ReleasesThenUpgradesThenNotifies()
        {
            _flow.BeginMaintenance();
            UnitSpawnId last = Own(1, 1, 1);

            _flow.HandleSummoned(last);

            Assert.That(_log, Is.EqualTo(new[]
            {
                "제거 생성 2", "제거 생성 3", "승급 생성 1", "제거 알림 생성 2", "제거 알림 생성 3", "승급 알림 생성 1",
            }));
            AssertOnlySurvivor(star: 2);
            Assert.That(_flow.IsProcessing, Is.False);
        }

        [Test]
        public void HandleSummoned_NineSame_ChainsToMaxStar()
        {
            _flow.BeginMaintenance();

            _flow.HandleSummoned(Own(1, 1, 1, 1, 1, 1, 1, 1, 1));

            AssertOnlySurvivor(star: 3);
        }

        [Test]
        public void HandleSummoned_OutsideMaintenance_WaitsUntilMaintenance()
        {
            _flow.HandleSummoned(Own(1, 1));
            Assert.That(_log, Is.Empty);

            _flow.HandleSummoned(Own(1));
            Assert.That(_log, Is.EqualTo(new[] { "불가 알림 생성 3" }));

            _flow.BeginMaintenance();
            AssertOnlySurvivor(star: 2);

            _flow.EndMaintenance();
            _log.Clear();
            _flow.HandleSummoned(Own(2, 2));
            Assert.That(_log, Is.EqualTo(new[] { "불가 알림 생성 5" }));
        }

        [Test]
        public void HandleSummoned_FromNotice_ContinuesInOuterLoop()
        {
            _flow.BeginMaintenance();
            _onLog = text =>
            {
                if (text == "제거 알림 생성 2")
                {
                    _flow.HandleSummoned(Own(1, 1, 1));
                    Assert.That(_log, Has.None.EqualTo("제거 생성 5"), "진행 중인 합성의 알림이 끝나기 전에 시작하면 안 된다.");
                }
            };

            _flow.HandleSummoned(Own(1, 1, 1));

            Assert.That(_log, Has.Member("승급 생성 4"));
            Assert.That(_log.IndexOf("제거 생성 5"), Is.GreaterThan(_log.IndexOf("승급 알림 생성 1")));
        }

        [Test]
        public void TryEnhance_Star2ToStar3_ReleasesThenReinforces()
        {
            _flow.BeginMaintenance();
            Own(3, 2);

            Assert.That(_flow.TryEnhance(Id(2), Id(1)), Is.True);

            Assert.That(_log, Is.EqualTo(new[] { "제거 생성 2", "강화 생성 1 +1", "제거 알림 생성 2", "강화 알림 생성 1" }));
        }

        [Test]
        public void TryEnhance_SameUnitMissingUnitOrCombat_ChangesNothing()
        {
            Own(3, 3);
            Assert.That(_flow.TryEnhance(Id(2), Id(1)), Is.False, "정비가 아닐 때");

            _flow.BeginMaintenance();
            Assert.That(_flow.TryEnhance(Id(1), Id(1)), Is.False, "같은 소환수");
            Assert.That(_flow.TryEnhance(Id(9), Id(1)), Is.False, "없는 재료");
            Assert.That(_log, Is.Empty);
        }

        [Test]
        public void TryEnhance_ReleaseNoticeThrows_StillNotifiesCompletionAndRecovers()
        {
            _flow.BeginMaintenance();
            Own(3, 2, 2);
            _onLog = text =>
            {
                if (text == "제거 알림 생성 2")
                {
                    throw new ArgumentException();
                }
            };

            Assert.That(() => _flow.TryEnhance(Id(2), Id(1)), Throws.ArgumentException);

            Assert.That(_log.Last(), Is.EqualTo("강화 알림 생성 1"));
            Assert.That(_flow.TryEnhance(Id(3), Id(1)), Is.True);
        }

        private void AssertOnlySurvivor(int star)
        {
            Assert.That(_stars.Keys, Is.EqualTo(new[] { Id(1) }));
            Assert.That(_stars[Id(1)], Is.EqualTo(star));
        }

        /// <summary>주어진 성급의 소환수를 차례로 보유하고 마지막 소환수를 돌려준다.</summary>
        private UnitSpawnId Own(params int[] stars)
        {
            foreach (int star in stars)
            {
                _lastId++;
                _stars.Add(Id(_lastId), star);
            }
            return Id(_lastId);
        }

        private static UnitSpawnId Id(int number)
        {
            return new UnitSpawnId(number);
        }

        private void Log(string text)
        {
            _log.Add(text);
            _onLog?.Invoke(text);
        }
    }
}
