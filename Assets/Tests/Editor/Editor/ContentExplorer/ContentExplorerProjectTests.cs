using System;
using System.Linq;
using NUnit.Framework;
using Tatica.Battle.Bootstrap;
using Tatica.Editor.ContentExplorer;
using UnityEditor;
using UnityEngine.UIElements;

namespace Tatica.Tests.Editor.Editor.ContentExplorer
{
    /// <summary>실제 프로젝트에서 캐릭터마다 이어지는 파일을 모두 찾는지 창을 띄우지 않고 검사한다.</summary>
    public class ContentExplorerProjectTests
    {
        private const string Game = "Assets/Game/";
        private const string FireArrow = Game + "Skills/불화살/불화살.asset";

        private ContentCatalog _catalog;

        [OneTimeSetUp]
        public void BuildCatalog()
        {
            _catalog = ContentCatalogBuilder.Build();
        }

        [TestCase("데마시아", 100, "FreljordSynergy")]
        [TestCase("녹서스", 200, "WarmongerSynergy")]
        [TestCase("빌지워터", 300, "GunslingerSynergy")]
        [TestCase("슈리마", 400, "ArcanistSynergy")]
        public void Overview_Summoner_ShowsWholeCharacterOnOneScreen(string name, int group, string implementation)
        {
            string root = $"{Game}Summoners/{name}/";
            var overview = new ContentOverview(_catalog, Find($"{root}Definition/{name} 소환술사.asset"));

            Assert.That(GetPaths(overview, "출전구성"), Is.EqualTo(new[] { $"{root}Definition/{name} 출전구성.asset" }));
            Assert.That(GetPaths(overview, "정의·유닛"),
                Is.SupersetOf(new[] { $"{root}Definition/{name} 소환술사.asset", $"{root}Definition/{name} 유닛.asset" }));
            Assert.That(GetPaths(overview, "심상·시너지"), Does.Contain($"{root}Synergy/{name}.asset"));
            Assert.That(GetPaths(overview, "설정·실행 코드"), Does.Contain($"{root}Synergy/Application/{implementation}.cs"));
            Assert.That(GetPaths(overview, "리소스"), Does.Contain($"{root}Visuals/Portraits/{name}.png"));
            Assert.That(GetPaths(overview, "시험"), Has.Some.StartsWith($"Assets/Tests/Editor/Summoners/{name}/"));
            Assert.That(GetPaths(overview, "시험"), Does.Contain("Assets/Tests/Editor/Summoners/SummonerContentTests.cs"));
            Assert.That(GetSection(overview, "소환수").Rows.Where(row => row.Depth == 0).Select(row => row.Item.Id),
                Is.EqualTo(Enumerable.Range(group + 1, 8).Cast<int?>()));
            Assert.That(GetPaths(overview, "공용 스킬·효과·자료"), Does.Contain(FireArrow));
        }

        [Test]
        public void GetCharacters_EverySummon_OwnsItsUnitAndSharesFireArrow()
        {
            ContentItem[] summons = _catalog.Items
                .Where(item => item.Kind == ContentKind.Loadout && item.OwnerFolder.StartsWith("Summons/", StringComparison.Ordinal))
                .ToArray();
            Assert.That(summons, Has.Length.EqualTo(32));

            foreach (ContentItem summon in summons)
            {
                ContentItem unit = Find(summon.Path.Replace("출전구성", "유닛"));
                Assert.That(_catalog.GetCharacters(unit), Is.EqualTo(new[] { summon }), unit.Path);
            }
            Assert.That(_catalog.GetCharacters(Find(FireArrow)), Is.SupersetOf(summons));
        }

        [Test]
        public void Overview_SharedSkill_ShowsImplementationAndUsers()
        {
            var overview = new ContentOverview(_catalog, Find(FireArrow));

            Assert.That(GetPaths(overview, "설정·실행 코드"), Is.SupersetOf(new[]
            {
                Game + "Skills/불화살/Application/FireArrowSkill.cs",
                Game + "Skills/불화살/Infrastructure/FireArrowAsset.cs",
            }));
            Assert.That(GetPaths(overview, "시험"), Does.Contain("Assets/Tests/Editor/Skills/불화살/FireArrowTests.cs"));
            Assert.That(GetSection(overview, "사용처").Rows.Count(row => row.Item.IsCharacter), Is.GreaterThanOrEqualTo(32));
        }

        [Test]
        public void Links_EverySkillAndSynergy_ReachRegisteredImplementation()
        {
            string[] registered = BattleSkills.Registrations.Select(each => each.SkillType.Name)
                .Concat(BattleSynergies.Registrations.Select(each => each.BehaviorType.Name)).ToArray();

            foreach (ContentItem item in _catalog.Items
                .Where(item => item.Kind == ContentKind.Skill || item.Kind == ContentKind.Synergy))
            {
                ContentLink behavior = _catalog.GetOutgoing(item)
                    .Single(link => link.Label.StartsWith("동작 키", StringComparison.Ordinal));
                Assert.That(behavior.State, Is.EqualTo(ContentLinkState.Connected), $"{item.Path}: {behavior.Reason}");
                Assert.That(registered, Does.Contain(_catalog.Get(behavior.ToGuid).FileName), item.Path);
            }
        }

        [Test]
        public void Build_EmptyRegistrations_ReportsKeysAsBroken()
        {
            ContentCatalog catalog = ContentCatalogBuilder.Build(new SkillRegistration[0], new SynergyRegistration[0]);

            Assert.That(catalog.BrokenLinks.Where(link => link.Label == "동작 키 'FireArrow'").Select(link => link.Reason),
                Is.EqualTo(new[] { "Bootstrap 등록 목록에 없는 키다." }));
        }

        [Test]
        public void DescribeUse_PortraitInSharedPrefab_NamesPrefabInsteadOfOwnOnly()
        {
            string portrait = ContentOverview.DescribeUse(_catalog, Find(Game + "Summoners/슈리마/Visuals/Portraits/슈리마.png"));
            string helper = ContentOverview.DescribeUse(
                _catalog, Find(Game + "Summoners/녹서스/Synergy/Application/WarmongerEffect.cs"));

            Assert.That(portrait, Does.StartWith("캐릭터 1명 · 슈리마").And.Contains("SynergyIndicator"));
            Assert.That(helper, Is.EqualTo("소속 · Summoners/녹서스"));
        }

        [Test]
        public void BrokenLinks_DefinitionsScenesAndPrefabs_HaveOnlyKnownCase()
        {
            string[] broken = _catalog.BrokenLinks
                .Select(link => $"{_catalog.Get(link.FromGuid).Path} {link.Label}")
                .ToArray();

            // 오래전에 지워진 기본 애니메이터를 가리킨다. 실행할 때 유닛 정의의 애니메이터로 바꾼다.
            Assert.That(broken, Is.EqualTo(new[] { Game + "Battle/Units/Infrastructure/Prefabs/Unit.prefab m_Controller" }));
        }

        [Test]
        public void DescribeId_SummonersWithZero_ExplainsInsteadOfError()
        {
            ContentItem summoner = Find(Game + "Summoners/녹서스/Definition/녹서스 소환술사.asset");

            Assert.That(ContentOverview.DescribeId(_catalog, summoner), Does.StartWith("ID 0 · 같은 ID"));
            Assert.That(_catalog.GetIncoming(Find(Game + "Summoners/녹서스/Definition/녹서스 출전구성.asset"))
                .Select(link => _catalog.Get(link.FromGuid).Kind), Does.Contain(ContentKind.Scene), "씬의 편성이 사용처에 나온다.");
        }

        [Test]
        public void View_SearchAndOpen_ShowsSectionsWithoutRereadingProject()
        {
            int builds = 0;
            var view = new ContentExplorerView(() =>
            {
                builds++;
                return _catalog;
            });
            ContentItem spearman = Find(Game + "Summons/102_창술사/Definition/102_창술사 출전구성.asset");

            view.Refresh();
            view.Search("102");
            view.Open(spearman.Guid);

            Assert.That(view.Results, Does.Contain(spearman));
            Assert.That(view.Overview.Selected, Is.SameAs(spearman));
            Assert.That(view.Query<Foldout>().ToList(), Has.Count.EqualTo(view.Overview.Sections.Count));
            Assert.That(builds, Is.EqualTo(1), "검색과 이동은 만든 목록을 다시 쓴다.");

            view.Refresh();
            Assert.That(view.Overview.Selected, Is.SameAs(spearman), "다시 읽어도 보던 항목을 유지한다.");

            view.Open("없는 파일");
            Assert.That(view.Overview, Is.Null);
        }

        [Test]
        public void View_SelectSameResultAfterFollowingLink_ReturnsToResult()
        {
            var view = new ContentExplorerView(() => _catalog);
            view.Refresh();
            view.Search("102");
            ContentItem first = view.Results[0];

            view.Select(0);
            Assert.That(view.Overview.Selected, Is.SameAs(first));

            view.Open(AssetDatabase.AssetPathToGUID(FireArrow));
            view.Select(0);
            Assert.That(view.Overview.Selected, Is.SameAs(first));
        }

        private ContentItem Find(string path)
        {
            return _catalog.Get(AssetDatabase.AssetPathToGUID(path));
        }

        private static ContentSection GetSection(ContentOverview overview, string title)
        {
            return overview.Sections.Single(section => section.Title == title);
        }

        private static string[] GetPaths(ContentOverview overview, string title)
        {
            return GetSection(overview, title).Rows.Select(row => row.Item.Path).ToArray();
        }
    }
}
