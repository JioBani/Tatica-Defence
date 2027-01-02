using System.Linq;
using NUnit.Framework;
using Tatica.Editor.ContentExplorer;

namespace Tatica.Tests.Editor.Editor.ContentExplorer
{
    /// <summary>프로젝트와 무관한 작은 목록으로 공유 판정, 검색과 끊긴 연결의 구분을 검사한다.</summary>
    public class ContentCatalogTests
    {
        private static readonly ContentItem First = Create("a1", ContentKind.Loadout, "첫째", 0);
        private static readonly ContentItem Second = Create("a2", ContentKind.Loadout, "둘째", 0);
        private static readonly ContentItem FirstUnit = Create("b1", ContentKind.Unit, "첫째 유닛", 10);
        private static readonly ContentItem SharedSkill = Create("c1", ContentKind.Skill, "공용 스킬", 1);
        private static readonly ContentItem SkillCode = new ContentItem("d1", "Assets/Game/Skills/공용/Skill.cs", ContentKind.Code);

        private static readonly ContentItem[] Items = { First, Second, FirstUnit, SharedSkill, SkillCode };

        private static readonly ContentLink[] Links =
        {
            ContentLink.Connect("a1", "unit", "b1"),
            ContentLink.Connect("a1", "skill", "c1"),
            ContentLink.Connect("a2", "skill", "c1"),
            ContentLink.Connect("c1", "동작 키", "d1"),
            ContentLink.LeaveEmpty("a2", "unit"),
            ContentLink.Break("b1", "icon", "없음"),
        };

        private ContentCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _catalog = new ContentCatalog(Items, Links);
        }

        [Test]
        public void GetCharacters_OneOrMoreUsers_SeparatesOwnAndShared()
        {
            Assert.That(_catalog.GetCharacters(FirstUnit), Is.EqualTo(new[] { First }));
            Assert.That(_catalog.IsShared(FirstUnit), Is.False);
            Assert.That(_catalog.GetCharacters(SharedSkill), Is.EquivalentTo(new[] { First, Second }));
            Assert.That(_catalog.IsShared(SkillCode), Is.True, "공유 스킬의 구현도 공유다.");
        }

        [Test]
        public void GetIncoming_SharedSkill_ReturnsEveryUser()
        {
            Assert.That(_catalog.GetIncoming(SharedSkill).Select(link => link.FromGuid), Is.EquivalentTo(new[] { "a1", "a2" }));
        }

        [Test]
        public void BrokenLinks_EmptyField_IsNotReported()
        {
            Assert.That(_catalog.BrokenLinks.Select(link => link.Label), Is.EqualTo(new[] { "icon" }));
        }

        [Test]
        public void Search_IdOrName_FindsDefinitionsOnly()
        {
            Assert.That(_catalog.Search("0").Take(2), Is.EquivalentTo(new[] { First, Second }), "같은 ID는 모두 나온다.");
            Assert.That(_catalog.Search("공용"), Is.EqualTo(new[] { SharedSkill }));
            Assert.That(_catalog.Search("Skill.cs"), Is.Empty);
            Assert.That(_catalog.CountSameId(First), Is.EqualTo(2));
        }

        [Test]
        public void DescribeId_SharedOrUniqueId_ExplainsOnlyShared()
        {
            Assert.That(ContentOverview.DescribeId(_catalog, First), Does.StartWith("ID 0 · 같은 ID 2개"));
            Assert.That(ContentOverview.DescribeId(_catalog, FirstUnit), Is.EqualTo("ID 10"));
        }

        [Test]
        public void Constructor_LinkToUnknownFile_Throws()
        {
            Assert.That(() => new ContentCatalog(Items, new[] { ContentLink.Connect("a1", "unit", "zz") }),
                Throws.ArgumentException.With.Message.Contains("unit"));
        }

        [Test]
        public void ReadReferences_ListAndBuiltIn_KeepsFieldAndSkipsBuiltIn()
        {
            const string guid = "0123456789abcdef0123456789abcdef";
            string text = "  m_Script: {fileID: 1, guid: 0000000000000000f000000000000000, type: 0}\n"
                + "  pool:\n"
                + $"  - {{fileID: 1, guid: {guid}, type: 2}}\n"
                + $"  - {{fileID: 1, guid: {guid}, type: 2}}\n";

            Assert.That(ContentFileText.ReadReferences(text), Is.EqualTo(new[] { ("pool", guid) }));
        }

        private static ContentItem Create(string guid, ContentKind kind, string name, int id)
        {
            return new ContentItem(guid, $"Assets/Game/Content/{name}.asset", kind, name, id);
        }
    }
}
