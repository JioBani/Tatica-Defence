using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Tatica.Battle.Bootstrap;
using Tatica.Battle.Rounds.Application.Contracts;
using Tatica.Battle.Rounds.Infrastructure.Contracts;
using Tatica.Battle.SummonTerminal.Infrastructure.Contracts;
using Tatica.Battle.Synergies.Infrastructure.Contracts;
using Tatica.Content.Summoners.Infrastructure;
using Tatica.Shared;
using Tatica.Shared.Infrastructure;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tatica.Tests.Editor.Battle.Bootstrap
{
    /// <summary>실제 전장 씬을 조립해, 계약을 받겠다고 선언한 컴포넌트가 빠짐없이 한 번 연결되는지 검사한다.</summary>
    public class BattleConnectionTests
    {
        private const string BattleScenePath = "Assets/Scenes/Battle/Battle.unity";

        private readonly List<GameObject> _prefabs = new List<GameObject>();

        private Scene _scene;

        [SetUp]
        public void SetUp()
        {
            _scene = EditorSceneManager.OpenScene(BattleScenePath, OpenSceneMode.Additive);
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.CloseScene(_scene, true);
            foreach (GameObject prefab in _prefabs)
            {
                UnityEngine.Object.DestroyImmediate(prefab);
            }
            _prefabs.Clear();
        }

        [Test]
        public void Assemble_BattleScene_ConnectsEveryReceiver()
        {
            Assemble();

            MonoBehaviour[] receivers = _scene.GetRootGameObjects().SelectMany(FindReceivers).ToArray();

            Assert.That(receivers, Is.Not.Empty);
            AssertConnected(receivers);
        }

        [Test]
        public void Spawn_EveryPooledPrefab_ConnectsEveryReceiver()
        {
            Assemble();
            ObjectPooler pooler = FindSingle<ObjectPooler>();
            GameObject[] prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(prefab => prefab != null && prefab.GetComponent<Poolable>() != null)
                .ToArray();

            MonoBehaviour[] receivers = prefabs
                .SelectMany(prefab => FindReceivers(pooler.Spawn(prefab, pooler.transform)))
                .ToArray();

            Assert.That(receivers, Is.Not.Empty);
            AssertConnected(receivers);
        }

        [Test]
        public void Assemble_NewReceiverOfProvidedContract_ConnectsOnceWithoutRegistration()
        {
            var view = new GameObject("NewView");
            view.SetActive(false);
            view.transform.SetParent(FindSingle<BattleBootstrap>().transform);
            RoundReceiver sceneReceiver = view.AddComponent<RoundReceiver>();

            var prefab = new GameObject("NewPooledObject");
            _prefabs.Add(prefab);
            prefab.AddComponent<Poolable>();
            prefab.AddComponent<RoundReceiver>();

            Assemble();
            ObjectPooler pooler = FindSingle<ObjectPooler>();
            GameObject first = pooler.Spawn(prefab, pooler.transform);
            first.GetComponent<Poolable>().DeSpawn();
            GameObject reused = pooler.Spawn(prefab, pooler.transform);

            RoundReceiver pooledReceiver = reused.GetComponent<RoundReceiver>();
            Assert.That(reused, Is.SameAs(first), "풀이 같은 객체를 다시 쓴다.");
            Assert.That(sceneReceiver.ConnectionCount, Is.EqualTo(1));
            Assert.That(pooledReceiver.ConnectionCount, Is.EqualTo(1));
            Assert.That(sceneReceiver.Round, Is.Not.Null);
            Assert.That(pooledReceiver.Round, Is.SameAs(sceneReceiver.Round));
        }

        [Test]
        public void Assemble_CurrentFormation_OffersEverySummonInIdOrder()
        {
            Assemble();

            int[] expected = GetSortedSummonIds(FindSingle<BattleEntry>().Loadouts.Summoners);
            Assert.That(expected, Is.Not.Empty);
            Assert.That(GetCandidateIds(), Is.EqualTo(expected), "순서가 바뀌면 같은 난수에서 다른 카드가 나온다.");
        }

        /// <summary>소환수는 편성을 거쳐서만 전장에 들어온다. 씬에 목록을 따로 두면 편성과 어긋날 수 있다.</summary>
        [Test]
        public void Scene_Summons_AreReferencedOnlyThroughFormation()
        {
            IEnumerable<string> summons = FindSingle<BattleEntry>().Loadouts.Summons
                .Select(summon => AssetDatabase.GetAssetPath(summon));

            Assert.That(AssetDatabase.GetDependencies(BattleScenePath, false).Intersect(summons), Is.Empty);
        }

        [Test]
        public void Assemble_FormationReplaced_ShopAndSynergiesFollow()
        {
            BattleEntry entry = FindSingle<BattleEntry>();
            FieldInfo field = typeof(BattleEntry).GetField("summoners", BindingFlags.Instance | BindingFlags.NonPublic);
            var current = (SummonerLoadoutAsset[])field.GetValue(entry);

            // 씬의 편성이 무엇이든 순서를 뒤집고 첫 소환술사를 뺀다. 한 명뿐이면 그대로 둔다.
            SummonerLoadoutAsset[] formation = current.Reverse().Take(Math.Max(1, current.Length - 1)).ToArray();
            field.SetValue(entry, formation);

            Assemble();
            SynergyCoordinator synergies = FindSingle<SynergyCoordinator>();
            synergies.PrepareSynergies(entry.Loadouts);

            int[] expected = GetSortedSummonIds(formation);
            SummonCoordinator summons = FindSingle<SummonCoordinator>();
            Assert.That(GetCandidateIds(), Is.EqualTo(expected));
            Assert.That(expected.Select(id => summons.GetLoadout(id).Unit.ID), Is.EqualTo(expected));
            foreach (int excluded in GetSortedSummonIds(current).Except(expected))
            {
                Assert.That(() => summons.GetLoadout(excluded), Throws.TypeOf<KeyNotFoundException>());
            }

            foreach (SummonerLoadoutAsset summoner in formation)
            {
                Assert.That(synergies.SynergyMembers[summoner.Summoner.SummonerEffect], Is.SupersetOf(summoner.Summoner.SummonPool));
            }
            Assert.That(synergies.SynergyMembers.Values.SelectMany(members => members).Select(unit => unit.Unit.ID).Distinct(),
                Is.EquivalentTo(expected), "빠진 소환술사의 소환수는 시너지에도 남지 않는다.");
            Assert.That(entry.Loadouts.Summons.Select(unit => synergies.GetSummonTrait(unit)), Has.All.Not.Null);
        }

        [Test]
        public void Provide_MissingOrRepeatedContract_Throws()
        {
            var connections = new DependencyConnections();
            connections.Provide<EventBus>(new EventBus());

            Assert.That(() => connections.Provide<EventBus>(new EventBus()), Throws.InvalidOperationException);
            Assert.That(() => connections.Provide<IRoundFlow>(null), Throws.ArgumentNullException);
        }

        /// <summary>편집 모드에서는 Awake가 불리지 않으므로 조립만 직접 실행한다.</summary>
        private void Assemble()
        {
            MethodInfo assemble = typeof(BattleBootstrap).GetMethod("Assemble", BindingFlags.Instance | BindingFlags.NonPublic);
            assemble.Invoke(FindSingle<BattleBootstrap>(), null);
        }

        private int[] GetCandidateIds()
        {
            return FindSingle<SummonCoordinator>().CreateCandidates().Select(candidate => candidate.UnitDefinitionId).ToArray();
        }

        private static int[] GetSortedSummonIds(IEnumerable<SummonerLoadoutAsset> formation)
        {
            return formation.SelectMany(summoner => summoner.Summoner.SummonPool)
                .Select(summon => summon.Unit.ID)
                .OrderBy(id => id)
                .ToArray();
        }

        private T FindSingle<T>() where T : Component
        {
            return _scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).Single();
        }

        private static IEnumerable<MonoBehaviour> FindReceivers(GameObject root)
        {
            return root.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(component => component != null && GetContracts(component).Any());
        }

        private static IEnumerable<Type> GetContracts(MonoBehaviour component)
        {
            return component.GetType().GetInterfaces()
                .Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IDependencyReceiver<>))
                .Select(type => type.GetGenericArguments()[0]);
        }

        private static void AssertConnected(IEnumerable<MonoBehaviour> receivers)
        {
            string[] missing = receivers
                .SelectMany(receiver => GetContracts(receiver)
                    .Where(contract => !HasValue(receiver, contract))
                    .Select(contract => $"{receiver.name}/{receiver.GetType().Name}: {contract}"))
                .ToArray();

            Assert.That(missing, Is.Empty);
        }

        /// <summary>받은 계약은 같은 타입의 필드에 보관한다. 상위 타입의 비공개 필드도 찾는다.</summary>
        private static bool HasValue(MonoBehaviour receiver, Type contract)
        {
            bool hasValue = false;
            for (Type type = receiver.GetType(); type != typeof(MonoBehaviour) && !hasValue; type = type.BaseType)
            {
                hasValue = type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly)
                    .Any(field => field.FieldType == contract && field.GetValue(receiver) != null);
            }
            return hasValue;
        }

        private sealed class RoundReceiver : MonoBehaviour, IDependencyReceiver<IRoundFlow>
        {
            public int ConnectionCount { get; private set; }

            public IRoundFlow Round { get; private set; }

            public void SetDependency(IRoundFlow round)
            {
                ConnectionCount++;
                Round = round;
            }
        }
    }
}
