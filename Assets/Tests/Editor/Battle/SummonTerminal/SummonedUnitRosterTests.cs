using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Common.Data.Units.UnitLoadOuts;
using Common.Scripts.Draggable;
using Common.Scripts.GlobalEventBus;
using Common.Scripts.ObjectPool;
using NUnit.Framework;
using Scenes.Battle.Feature.Events;
using Scenes.Battle.Feature.Unit.SummonedUnits;
using Scenes.Battle.Feature.Units;
using Tatica.Battle.Deployment.Application;
using Tatica.Battle.Deployment.Application.Contracts;
using Tatica.Battle.Deployment.Domain.Contracts;
using Tatica.Battle.Deployment.Infrastructure;
using Tatica.Battle.Deployment.Infrastructure.Contracts;
using Tatica.Battle.Deployment.Presentation;
using Tatica.Battle.Fusion.Infrastructure.Contracts;
using Tatica.Battle.SummonTerminal.Infrastructure;
using Tatica.Battle.Units.Domain.Contracts;
using Tests.Editor;
using UnityEngine;

namespace Tatica.Tests.Editor.Battle.SummonTerminal
{
    /// <summary>소환, 환원과 드래그가 씬의 목록, 칸과 풀에 반영되는 순서를 검사한다.</summary>
    public class SummonedUnitRosterTests
    {
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();
        private readonly List<string> _notices = new List<string>();

        private ObjectPooler _pooler;
        private UnitGenerator _generator;
        private SummonedUnitRoster _roster;
        private DeploymentCoordinator _coordinator;
        private GameObject _prefab;
        private BenchSlot[] _benches;

        [SetUp]
        public void SetUp()
        {
            _pooler = CreateRoot("Pool").AddComponent<ObjectPooler>();
            SetField(_pooler, typeof(ObjectPooler), "poolParent", _pooler.transform);

            _prefab = CreateRoot("SummonedUnit");
            _prefab.AddComponent<Poolable>();
            SummonedUnit summonedUnit = _prefab.AddComponent<SummonedUnit>();
            SetField(summonedUnit, typeof(SummonedUnit), "draggable", _prefab.AddComponent<Draggable2D>());

            _generator = CreateRoot("Generator").AddComponent<UnitGenerator>();
            SetField(_generator, typeof(UnitGenerator), "objectPooler", _pooler);
            SetField(_generator, typeof(UnitGenerator), "defenderPrefab", _prefab);
            SetField(_generator, typeof(UnitGenerator), "enemyField", CreateRoot("Field").transform);

            _roster = CreateRoot("Roster").AddComponent<SummonedUnitRoster>();
            SetField(_roster, typeof(SummonedUnitRoster), "unitGenerator", _generator);

            FusionCoordinator fusion = CreateRoot("Fusion").AddComponent<FusionCoordinator>();
            SetField(fusion, typeof(FusionCoordinator), "summonedUnitRoster", _roster);

            GameObject benchParent = CreateRoot("Benches");
            _benches = new[] { CreateBench(benchParent, 3f), CreateBench(benchParent, 5f) };
            _coordinator = CreateRoot("Deployment").AddComponent<DeploymentCoordinator>();
            SetField(_coordinator, typeof(DeploymentCoordinator), "summonedUnitRoster", _roster);
            SetField(_coordinator, typeof(DeploymentCoordinator), "benchParent", benchParent);
            SetField(_coordinator, typeof(DeploymentCoordinator), "battlefieldParent", CreateRoot("Battlefield"));

            _notices.Clear();
            GlobalEventBus.Subscribe<OnSummonedUnitPlacementChangedEventDto>(RecordPlacement);
            GlobalEventBus.Subscribe<OnSummonedUnitChangedEventDto>(RecordChange);
        }

        [TearDown]
        public void TearDown()
        {
            GlobalEventBus.Unsubscribe<OnSummonedUnitPlacementChangedEventDto>(RecordPlacement);
            GlobalEventBus.Unsubscribe<OnSummonedUnitChangedEventDto>(RecordChange);
            foreach (UnityEngine.Object created in _created)
            {
                // 풀로 돌아간 소환수는 풀과 함께 먼저 사라졌을 수 있다.
                if (created != null)
                {
                    UnityEngine.Object.DestroyImmediate(created);
                }
            }
            _created.Clear();
        }

        [Test]
        public void AddToBench_EmptyBench_CommitsBeforeNotifying()
        {
            SummonedUnit summonedUnit = Spawn(1);

            Action notify = _roster.AddToBench(summonedUnit);

            Assert.That(_roster.SummonedUnits, Is.EqualTo(new[] { summonedUnit }));
            Assert.That(FindCellIndex(summonedUnit), Is.EqualTo(0));
            Assert.That(summonedUnit.transform.position.x, Is.EqualTo(3f));
            Assert.That(summonedUnit.Placement, Is.EqualTo(Placement.Bench));
            Assert.That(_notices, Is.Empty);

            notify();
            Assert.That(_notices, Is.EqualTo(new[] { "배치 생성 1 Bench", "Spawn 생성 1 True" }));
        }

        [Test]
        public void HasBenchSpace_AllOccupied_ReturnsFalse()
        {
            _roster.AddToBench(Spawn(1));
            Assert.That(_roster.HasBenchSpace, Is.True);
            _roster.AddToBench(Spawn(2));

            Assert.That(_roster.HasBenchSpace, Is.False);
            Assert.That(() => _roster.AddToBench(Spawn(3)), Throws.InvalidOperationException);
            Assert.That(_roster.SummonedUnits, Has.Count.EqualTo(2));
        }

        [Test]
        public void Release_OwnedUnit_NotifiesBeforeReturningToPool()
        {
            SummonedUnit summonedUnit = Spawn(1);
            _roster.AddToBench(summonedUnit);

            Action notify = _roster.Release(summonedUnit);

            Assert.That(_roster.SummonedUnits, Is.Empty);
            Assert.That(FindCellIndex(summonedUnit), Is.Null);
            Assert.That(summonedUnit.gameObject.activeSelf, Is.True);
            Assert.That(_notices, Is.Empty);

            notify();
            Assert.That(_notices, Is.EqualTo(new[] { "Despawn 생성 1 True" }));
            Assert.That(summonedUnit.gameObject.activeSelf, Is.False);
            Assert.That(() => _roster.Release(summonedUnit), Throws.InvalidOperationException);
        }

        // 같은 줄의 좌표에는 끝자리 차이를 넣어 반올림까지 확인한다.
        [TestCase(4f, 0f, 3f, 0.001f, TestName = "GetOrder_SameHeight_PrefersLeft")]
        [TestCase(3f, 0f, 4f, 1f, TestName = "GetOrder_DifferentHeight_PrefersUpper")]
        public void GetOrder_CellPositions_PrefersSecondBench(float firstX, float firstY, float secondX, float secondY)
        {
            _benches[0].transform.position = new Vector3(firstX, firstY);
            _benches[1].transform.position = new Vector3(secondX, secondY);

            _roster.AddToBench(Spawn(1));
            _roster.AddToBench(Spawn(2));

            IDeployment deployment = _coordinator.Deployment;
            Assert.That(deployment.GetOrder(new UnitSpawnId(2)), Is.LessThan(deployment.GetOrder(new UnitSpawnId(1))));
        }

        [Test]
        public void EndDrag_OverOccupiedBench_SwapsInOneNotice()
        {
            BeginMaintenance();
            SummonedUnit dragged = Spawn(1);
            SummonedUnit other = Spawn(2);
            _roster.AddToBench(dragged);
            _roster.AddToBench(other);

            Drag(dragged, _benches[1]).EndDrag();

            Assert.That(FindCellIndex(dragged), Is.EqualTo(1));
            Assert.That(FindCellIndex(other), Is.EqualTo(0));
            Assert.That(dragged.transform.position.x, Is.EqualTo(5f));
            Assert.That(other.transform.position.x, Is.EqualTo(3f));
            Assert.That(_notices, Is.EqualTo(new[] { "배치 생성 1 Bench, 생성 2 Bench" }));
        }

        [Test]
        public void EndDrag_OverOwnBenchOrNothing_ReturnsWithoutNotice()
        {
            BeginMaintenance();
            SummonedUnit summonedUnit = Spawn(1);
            _roster.AddToBench(summonedUnit);

            Draggable2D draggable = Drag(summonedUnit, _benches[0]);
            summonedUnit.transform.position += new Vector3(0.2f, 0f);
            draggable.EndDrag();
            Assert.That(summonedUnit.transform.position.x, Is.EqualTo(3f));

            draggable.BeginDrag();
            summonedUnit.transform.position = new Vector3(50f, 50f);
            draggable.EndDrag();
            Assert.That(summonedUnit.transform.position.x, Is.EqualTo(3f));
            Assert.That(_notices, Is.Empty);
        }

        [Test]
        public void EndDrag_ReleasedOverEmptyBench_LeavesBenchEmpty()
        {
            BeginMaintenance();
            SummonedUnit summonedUnit = Spawn(1);
            _roster.AddToBench(summonedUnit);
            Draggable2D draggable = Drag(summonedUnit, _benches[1]);
            draggable.OnDragEnd += () => ReleaseAndDisable(summonedUnit);

            draggable.EndDrag();

            Assert.That(summonedUnit.gameObject.activeSelf, Is.False);
            Assert.That(_coordinator.Deployment.GetCount(Placement.Bench), Is.Zero);
            Assert.That(_notices, Is.EqualTo(new[] { "Despawn 생성 1 True" }));
        }

        [Test]
        public void EndDrag_RespawnedDuringDragEnd_KeepsNewPlacement()
        {
            BeginMaintenance();
            SummonedUnit summonedUnit = Spawn(1);
            _roster.AddToBench(summonedUnit);
            Draggable2D draggable = Drag(summonedUnit, _benches[1]);
            draggable.OnDragEnd += () =>
            {
                ReleaseAndDisable(summonedUnit);
                Assert.That(Spawn(2), Is.SameAs(summonedUnit), "풀에서 같은 객체가 다시 나와야 한다.");
                _roster.AddToBench(summonedUnit);
            };

            draggable.EndDrag();

            Assert.That(FindCellIndex(summonedUnit), Is.EqualTo(0), "이전 소환수의 드래그가 새 소환수를 옮기면 안 된다.");
            Assert.That(summonedUnit.transform.position.x, Is.EqualTo(3f));
        }

        [Test]
        public void Disable_WhileDragging_CancelsOnceAndIgnoresLateEnd()
        {
            BeginMaintenance();
            SummonedUnit summonedUnit = Spawn(1);
            _roster.AddToBench(summonedUnit);
            Draggable2D draggable = Drag(summonedUnit, _benches[1]);
            var events = new List<string>();
            draggable.OnDragEnd += () => events.Add("끝");
            draggable.OnDragCancel += () => events.Add("취소");

            Disable(draggable);
            Disable(draggable);
            draggable.EndDrag();

            Assert.That(events, Is.EqualTo(new[] { "취소" }));
            Assert.That(FindCellIndex(summonedUnit), Is.EqualTo(0));
        }

        [Test]
        public void FindRefundable_ReusedObject_RejectsPreviousSpawn()
        {
            var units = new RosterSummonedUnits(_roster, _ => null);
            SummonedUnit summonedUnit = Spawn(1);
            summonedUnit.Loadout = Create<UnitLoadoutAsset>();
            _roster.AddToBench(summonedUnit);
            Assert.That(units.FindRefundable(new UnitSpawnId(1)), Is.Not.Null);

            units.Release(new UnitSpawnId(1))();
            summonedUnit.AssignSpawnId(2);
            _roster.AddToBench(summonedUnit);

            Assert.That(units.FindRefundable(new UnitSpawnId(1)), Is.Null);
            Assert.That(units.FindRefundable(UnitSpawnId.None), Is.Null);
            Assert.That(units.FindRefundable(new UnitSpawnId(2)), Is.Not.Null);
        }

        [Test]
        public void CreateSummonedUnit_InitializationFails_ReturnsObjectToPool()
        {
            // 능력치 표가 없는 출전 구성은 초기화 중에 실패한다.
            UnitLoadoutAsset broken = Create<UnitLoadoutAsset>();

            Assert.That(() => _roster.CreateSummonedUnit(broken, 1), Throws.Exception);

            SummonedUnit[] spawned = _pooler.GetComponentsInChildren<SummonedUnit>(true);
            Assert.That(spawned, Has.Length.EqualTo(1));
            Assert.That(spawned[0].gameObject.activeSelf, Is.False);
            Assert.That(_roster.SummonedUnits, Is.Empty);
            Assert.That(_notices, Is.Empty);
        }

        private void RecordPlacement(OnSummonedUnitPlacementChangedEventDto dto)
        {
            _notices.Add("배치 " + string.Join(", ", dto.Changes.Select(change => $"{change.unit.SpawnId} {change.placement}")));
        }

        private void RecordChange(OnSummonedUnitChangedEventDto dto)
        {
            _notices.Add($"{dto.Change} {dto.SummonedUnit.SpawnId} {dto.SummonedUnit.gameObject.activeSelf}");
        }

        /// <summary>씬에서 찾은 칸을 그대로 쓰고, 라운드와 터미널이 정하는 조건만 정비 중으로 바꾼다.</summary>
        private void BeginMaintenance()
        {
            Dictionary<CellId, Vector3> positions = _benches.ToDictionary(
                bench => _coordinator.GetCellId(bench.transform), bench => bench.transform.position);
            SetField(_coordinator, typeof(DeploymentCoordinator), "_flow", new DeploymentFlow(
                positions.Keys, new RosterDeployedUnits(_roster, cell => positions[cell]),
                new MaintenanceConditions(), FusionCoordinator.Instance.Fusion));
        }

        /// <summary>소환수를 들어 칸 위로 옮긴다. 놓는 것은 시험이 한다.</summary>
        private static Draggable2D Drag(SummonedUnit summonedUnit, BenchSlot target)
        {
            Draggable2D draggable = summonedUnit.GetComponent<Draggable2D>();
            draggable.BeginDrag();
            summonedUnit.transform.position = target.transform.position;
            Physics2D.SyncTransforms();
            Collider2D underDrop = Physics2D.OverlapPoint(summonedUnit.transform.position, LayerMask.GetMask("DropZone"));
            Assert.That(underDrop, Is.SameAs(target.GetComponent<Collider2D>()), "놓는 자리에 칸이 있어야 한다.");
            return draggable;
        }

        private void ReleaseAndDisable(SummonedUnit summonedUnit)
        {
            _roster.Release(summonedUnit)();
            Disable(summonedUnit.GetComponent<Draggable2D>());
        }

        /// <summary>편집 모드에서는 비활성화해도 OnDisable이 불리지 않으므로 직접 부른다.</summary>
        private static void Disable(Draggable2D draggable)
        {
            typeof(Draggable2D).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(draggable, null);
        }

        private int? FindCellIndex(SummonedUnit summonedUnit)
        {
            return _coordinator.Deployment.FindCell(summonedUnit.SpawnId)?.Index;
        }

        private SummonedUnit Spawn(long id)
        {
            SummonedUnit summonedUnit = _pooler.Spawn(_prefab, null).GetComponent<SummonedUnit>();
            _created.Add(summonedUnit.gameObject);
            summonedUnit.AssignSpawnId(id);
            return summonedUnit;
        }

        private static BenchSlot CreateBench(GameObject parent, float x)
        {
            var root = new GameObject($"Bench {x}(Test)") { layer = LayerMask.NameToLayer("DropZone") };
            root.transform.SetParent(parent.transform);
            root.transform.position = new Vector3(x, 0f, 0f);
            root.AddComponent<BoxCollider2D>();
            return root.AddComponent<BenchSlot>();
        }

        private GameObject CreateRoot(string name)
        {
            var root = new GameObject(name + "(Test)");
            _created.Add(root);
            return root;
        }

        private T Create<T>() where T : ScriptableObject
        {
            T asset = ScriptableObject.CreateInstance<T>();
            _created.Add(asset);
            return asset;
        }

        private static void SetField(object target, Type type, string name, object value)
        {
            type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }

        private sealed class MaintenanceConditions : IDeploymentConditions
        {
            public bool IsMaintenance => true;

            public int DeploymentLimit => 1;
        }
    }
}
