using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tatica.Battle.Synergies.Application;
using Tatica.Battle.Synergies.Application.Contracts;
using Tatica.Battle.Units.Domain.Contracts;
using Tatica.Content.Synergies;

namespace Tatica.Tests.Editor.Battle.Synergies
{
    /// <summary>배치 변화에서 차이만 반영하는지, 확정한 뒤 정해진 순서로 한 번 알리는지 검사한다.</summary>
    public class SynergySessionTests
    {
        private SynergyDefinition _a;
        private SynergyDefinition _b;
        private RecordingHost _host;
        private SynergySession _session;

        [SetUp]
        public void SetUp()
        {
            _a = new SynergyDefinition(1, "A", "Plain", new[] { 2, 3 });
            _b = new SynergyDefinition(2, "B", "Plain", new[] { 1 });
            _host = new RecordingHost();
            _session = new SynergySession(new[] { _a, _b }, _host);
        }

        [Test]
        public void ApplyChanges_TierReached_ShowsAppliesThenPublishesOnce()
        {
            Deploy(1, _a);
            _host.Log.Clear();

            Deploy(2, _a);

            Assert.That(_host.Log, Is.EqualTo(new[] { "Show A 2/0", "Apply A 1 True", "Apply A 2 True", "Publish A" }));
        }

        [Test]
        public void ApplyChanges_ActiveSynergy_ReachesNonHoldersWithFlag()
        {
            Deploy(1);

            Deploy(2, _b);

            Assert.That(_host.Log, Is.EqualTo(new[] { "Show B 1/0", "Apply B 1 False", "Apply B 2 True", "Publish B" }));
        }

        [Test]
        public void ApplyChanges_TierRises_KeepsAppliedEffects()
        {
            Deploy(1, _a);
            Deploy(2, _a);
            _host.Log.Clear();

            Deploy(3, _a);

            Assert.That(_host.Log, Is.EqualTo(new[] { "Show A 3/1", "Apply A 3 True", "Publish A" }));
        }

        [Test]
        public void ApplyChanges_TierLost_RemovesEveryEffectBeforeShowing()
        {
            Deploy(1, _a);
            Deploy(2, _a);
            _host.Log.Clear();

            _session.Withdraw(new UnitSpawnId(1));
            _session.ApplyChanges();

            Assert.That(_host.Log, Is.EqualTo(new[] { "Remove A 1", "Remove A 2", "Show A 1/-1", "Publish A" }));
        }

        [Test]
        public void ApplyChanges_SamePlacementAgain_DoesNothing()
        {
            Deploy(1, _b);
            _host.Log.Clear();

            Deploy(1, _b);

            Assert.That(_host.Log, Is.Empty);
        }

        [Test]
        public void ApplyChanges_SecondOfSameUnit_AppliesToItWithoutChangingCount()
        {
            _session.Deploy(new UnitSpawnId(1), 10, new[] { _b });
            _session.ApplyChanges();
            _host.Log.Clear();

            _session.Deploy(new UnitSpawnId(2), 10, new[] { _b });
            _session.ApplyChanges();

            Assert.That(_host.Log, Is.EqualTo(new[] { "Apply B 2 True", "Publish B" }));
        }

        [Test]
        public void ApplyChanges_SwapInOneRequest_ReplacesOnlyDifference()
        {
            Deploy(1, _a);
            Deploy(2, _a);
            _host.Log.Clear();

            _session.Withdraw(new UnitSpawnId(1));
            _session.Deploy(new UnitSpawnId(3), 3, new[] { _a });
            _session.ApplyChanges();

            Assert.That(_host.Log, Is.EqualTo(new[] { "Remove A 1", "Apply A 3 True", "Publish A" }));
        }

        [Test]
        public void ApplyChanges_TwoSynergiesChange_PublishesTogether()
        {
            Deploy(1, _a, _b);

            Assert.That(_host.Log.Count(entry => entry.StartsWith("Publish", StringComparison.Ordinal)), Is.EqualTo(1));
            Assert.That(_host.Log.Last(), Is.EqualTo("Publish A,B"));
        }

        [Test]
        public void BeginCombat_ChangesDuringCombat_ApplyAfterCombat()
        {
            Deploy(1, _b);
            _session.BeginCombat();
            _host.Log.Clear();

            _session.Withdraw(new UnitSpawnId(1));
            _session.ApplyChanges();
            Assert.That(_host.Log, Is.Empty);

            _session.EndCombat();
            Assert.That(_host.Log, Is.EqualTo(new[] { "Remove B 1", "Show B 0/-1", "Publish B" }));
        }

        [Test]
        public void ApplyChanges_RequestDuringNotice_RunsAfterCurrentNotice()
        {
            _host.OnPublished = () =>
            {
                _host.OnPublished = null;
                Deploy(2, _b);
                _host.Log.Add("통지 끝");
            };

            Deploy(1, _b);

            Assert.That(_host.Log, Is.EqualTo(new[]
            {
                "Show B 1/0", "Apply B 1 True", "Publish B", "통지 끝", "Show B 2/0", "Apply B 2 True", "Publish B",
            }));
        }

        [Test]
        public void ApplyChanges_ApplyThrows_RetryFinishesAndPublishes()
        {
            _host.OnApply = () =>
            {
                _host.OnApply = null;
                throw new InvalidOperationException("시험 예외");
            };
            Assert.That(() => Deploy(1, _b), Throws.InvalidOperationException);
            _host.Log.Clear();

            _session.ApplyChanges();

            Assert.That(_host.Log, Is.EqualTo(new[] { "Apply B 1 True", "Publish B" }));
        }

        /// <summary>스폰 번호와 같은 종류 번호로 배치하고 바로 반영한다.</summary>
        private void Deploy(int id, params SynergyDefinition[] synergies)
        {
            _session.Deploy(new UnitSpawnId(id), id, synergies);
            _session.ApplyChanges();
        }

        private sealed class RecordingHost : ISynergyHost
        {
            public List<string> Log { get; } = new List<string>();

            public Action OnApply { get; set; }

            public Action OnPublished { get; set; }

            public void Remove(SynergyDefinition synergy, UnitSpawnId unit)
            {
                Log.Add($"Remove {synergy.DisplayName} {GetNumber(unit)}");
            }

            public void Show(ISynergyState state)
            {
                Log.Add($"Show {state.Definition.DisplayName} {state.Count}/{state.ActiveTierIndex}");
            }

            public void Apply(SynergyDefinition synergy, UnitSpawnId unit, bool isHolder)
            {
                OnApply?.Invoke();
                Log.Add($"Apply {synergy.DisplayName} {GetNumber(unit)} {isHolder}");
            }

            public void PublishRecalculated(IReadOnlyList<SynergyDefinition> changed)
            {
                Log.Add("Publish " + string.Join(",", changed.Select(synergy => synergy.DisplayName)));
                OnPublished?.Invoke();
            }

            private static string GetNumber(UnitSpawnId unit)
            {
                return unit.ToString().Split(' ').Last();
            }
        }
    }
}
