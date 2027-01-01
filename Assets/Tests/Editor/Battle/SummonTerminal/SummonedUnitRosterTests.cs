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
using Scenes.Battle.Feature.Unit.Defenders;
using Scenes.Battle.Feature.Units;
using Scenes.Battle.Feature.WaitingAreas;
using Tatica.Battle.SummonTerminal.Infrastructure;
using Tatica.Battle.Units.Domain.Contracts;
using Tests.Editor;
using UnityEngine;

namespace Tatica.Tests.Editor.Battle.SummonTerminal
{
    /// <summary>소환과 환원이 씬의 목록, 대기석과 풀에 반영되는 순서를 검사한다.</summary>
    public class SummonedUnitRosterTests
    {
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();
        private readonly List<string> _notices = new List<string>();

        private ObjectPooler _pooler;
        private UnitGenerator _generator;
        private SummonedUnitRoster _roster;
        private GameObject _prefab;
        private ExclusiveDropZone2D[] _benches;

        [SetUp]
        public void SetUp()
        {
            _pooler = CreateRoot("Pool").AddComponent<ObjectPooler>();
            SetField(_pooler, typeof(ObjectPooler), "poolParent", _pooler.transform);

            _prefab = CreateRoot("Defender");
            _prefab.AddComponent<Poolable>();
            Defender defender = _prefab.AddComponent<Defender>();
            SetField(defender, typeof(Defender), "draggable", _prefab.AddComponent<Draggable2D>());

            _generator = CreateRoot("Generator").AddComponent<UnitGenerator>();
            SetField(_generator, typeof(UnitGenerator), "objectPooler", _pooler);
            SetField(_generator, typeof(UnitGenerator), "defenderPrefab", _prefab);
            SetField(_generator, typeof(UnitGenerator), "enemyField", CreateRoot("Field").transform);

            _roster = CreateRoot("Roster").AddComponent<SummonedUnitRoster>();
            SetField(_roster, typeof(SummonedUnitRoster), "unitGenerator", _generator);

            _benches = new[] { CreateBench("Bench 0", 3f), CreateBench("Bench 1", 4f) };
            CreateRoot("Benches").AddComponent<WaitingAreaReferences>().waitingAreas = _benches.ToList();

            _notices.Clear();
            GlobalEventBus.Subscribe<OnDefenderPlacementChangedEventDto>(RecordPlacement);
            GlobalEventBus.Subscribe<OnDefenderChangedEventDto>(RecordChange);
        }

        [TearDown]
        public void TearDown()
        {
            GlobalEventBus.Unsubscribe<OnDefenderPlacementChangedEventDto>(RecordPlacement);
            GlobalEventBus.Unsubscribe<OnDefenderChangedEventDto>(RecordChange);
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
            Defender defender = Spawn(1);

            Action notify = _roster.AddToBench(defender);

            Assert.That(_roster.Defenders, Is.EqualTo(new[] { defender }));
            Assert.That(_benches[0].occupant, Is.SameAs(defender.GetComponent<Draggable2D>()));
            Assert.That(defender.transform.position.x, Is.EqualTo(3f));
            Assert.That(defender.Placement, Is.EqualTo(Placement.WaitingArea));
            Assert.That(_notices, Is.Empty);

            notify();
            Assert.That(_notices, Is.EqualTo(new[] { "배치 WaitingArea", "Spawn 생성 1 True" }));
        }

        [Test]
        public void HasBenchSpace_AllOccupied_ReturnsFalse()
        {
            _roster.AddToBench(Spawn(1));
            Assert.That(_roster.HasBenchSpace, Is.True);
            _roster.AddToBench(Spawn(2));

            Assert.That(_roster.HasBenchSpace, Is.False);
            Assert.That(() => _roster.AddToBench(Spawn(3)), Throws.InvalidOperationException);
            Assert.That(_roster.Defenders, Has.Count.EqualTo(2));
        }

        [Test]
        public void Release_OwnedUnit_NotifiesBeforeReturningToPool()
        {
            Defender defender = Spawn(1);
            _roster.AddToBench(defender);

            Action notify = _roster.Release(defender);

            Assert.That(_roster.Defenders, Is.Empty);
            Assert.That(_benches[0].occupant, Is.Null);
            Assert.That(defender.gameObject.activeSelf, Is.True);
            Assert.That(_notices, Is.Empty);

            notify();
            Assert.That(_notices, Is.EqualTo(new[] { "Despawn 생성 1 True" }));
            Assert.That(defender.gameObject.activeSelf, Is.False);
            Assert.That(() => _roster.Release(defender), Throws.InvalidOperationException);
        }

        [Test]
        public void EndDrag_ReleasedOverEmptyBench_LeavesBenchEmpty()
        {
            Defender defender = Spawn(1);
            _roster.AddToBench(defender);
            Draggable2D draggable = defender.GetComponent<Draggable2D>();
            draggable.OnDragEnd += () => _roster.Release(defender)();

            _benches[1].gameObject.layer = LayerMask.NameToLayer("DropZone");
            defender.transform.position = _benches[1].transform.position;
            Physics2D.SyncTransforms();
            Collider2D underDrop = Physics2D.OverlapPoint(defender.transform.position, LayerMask.GetMask("DropZone"));
            Assert.That(underDrop, Is.SameAs(_benches[1].GetComponent<Collider2D>()), "놓는 자리에 빈 칸이 있어야 한다.");

            draggable.EndDrag();

            Assert.That(defender.gameObject.activeSelf, Is.False);
            Assert.That(_benches.Select(bench => bench.occupant), Is.All.Null);
            Assert.That(draggable.thisDropZone, Is.Null);
        }

        [Test]
        public void FindRefundable_ReusedObject_RejectsPreviousSpawn()
        {
            var units = new RosterSummonedUnits(_roster, _ => null);
            Defender defender = Spawn(1);
            defender.Loadout = Create<UnitLoadoutAsset>();
            _roster.AddToBench(defender);
            Assert.That(units.FindRefundable(new UnitSpawnId(1)), Is.Not.Null);

            units.Release(new UnitSpawnId(1))();
            defender.AssignSpawnId(2);
            _roster.AddToBench(defender);

            Assert.That(units.FindRefundable(new UnitSpawnId(1)), Is.Null);
            Assert.That(units.FindRefundable(UnitSpawnId.None), Is.Null);
            Assert.That(units.FindRefundable(new UnitSpawnId(2)), Is.Not.Null);
        }

        [Test]
        public void CreateDefender_InitializationFails_ReturnsObjectToPool()
        {
            // 능력치 표가 없는 출전 구성은 초기화 중에 실패한다.
            UnitLoadoutAsset broken = Create<UnitLoadoutAsset>();

            Assert.That(() => _roster.CreateDefender(broken, 1), Throws.Exception);

            Defender[] spawned = _pooler.GetComponentsInChildren<Defender>(true);
            Assert.That(spawned, Has.Length.EqualTo(1));
            Assert.That(spawned[0].gameObject.activeSelf, Is.False);
            Assert.That(_roster.Defenders, Is.Empty);
            Assert.That(_notices, Is.Empty);
        }

        private void RecordPlacement(OnDefenderPlacementChangedEventDto dto)
        {
            _notices.Add($"배치 {dto.placement}");
        }

        private void RecordChange(OnDefenderChangedEventDto dto)
        {
            _notices.Add($"{dto.Change} {dto.Defender.SpawnId} {dto.Defender.gameObject.activeSelf}");
        }

        private Defender Spawn(long id)
        {
            Defender defender = _pooler.Spawn(_prefab, null).GetComponent<Defender>();
            _created.Add(defender.gameObject);
            defender.AssignSpawnId(id);
            return defender;
        }

        private ExclusiveDropZone2D CreateBench(string name, float x)
        {
            GameObject root = CreateRoot(name);
            root.transform.position = new Vector3(x, 0f, 0f);
            root.AddComponent<BoxCollider2D>();
            return root.AddComponent<ExclusiveDropZone2D>();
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
    }
}
