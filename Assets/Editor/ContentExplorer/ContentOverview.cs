using System;
using System.Collections.Generic;
using System.Linq;

namespace Tatica.Editor.ContentExplorer
{
    /// <summary>한 화면의 한 줄. 파일이 있으면 그 파일로 이동할 수 있다.</summary>
    public sealed class ContentRow
    {
        public ContentRow(ContentItem item, string note = null, int depth = 0, bool isBroken = false)
        {
            Item = item;
            Note = note ?? string.Empty;
            Depth = depth;
            IsBroken = isBroken;
        }

        public ContentItem Item { get; }

        public string Note { get; }

        /// <summary>위 줄에 딸린 정도. 소환수 아래의 유닛과 스킬은 1이다.</summary>
        public int Depth { get; }

        public bool IsBroken { get; }
    }

    public sealed class ContentSection
    {
        public ContentSection(string title, IReadOnlyList<ContentRow> rows)
        {
            Title = title;
            Rows = rows;
        }

        public string Title { get; }

        public IReadOnlyList<ContentRow> Rows { get; }
    }

    /// <summary>선택한 항목에서 이어지는 파일을 묶은 한 화면. 소환술사를 고르면 출전구성부터 소환수의 공용 자료까지 모은다.</summary>
    public sealed class ContentOverview
    {
        private readonly ContentCatalog _catalog;
        private readonly HashSet<string> _roots;
        private readonly HashSet<string> _rootFolders;
        private readonly IReadOnlyList<ContentItem> _members;
        private readonly IReadOnlyList<ContentItem> _pool;
        private readonly List<ContentSection> _sections = new List<ContentSection>();

        public ContentOverview(ContentCatalog catalog, ContentItem selected)
        {
            _catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            Selected = selected ?? throw new ArgumentNullException(nameof(selected));

            ContentItem[] roots = FindRoots(selected);
            _roots = new HashSet<string>(roots.Select(item => item.Guid));
            _rootFolders = new HashSet<string>(roots.Select(item => item.OwnerFolder).Where(folder => folder.Length > 0));
            ContentItem[] reached = catalog.Follow(roots).ToArray();
            _pool = reached.Where(item => item.IsCharacter && !_roots.Contains(item.Guid)).ToArray();
            _members = reached.Except(_pool).ToArray();

            AddKinds("출전구성", ContentKind.SummonerLoadout, ContentKind.Loadout);
            AddKinds("정의·유닛", ContentKind.Summoner, ContentKind.Unit, ContentKind.StatTable, ContentKind.RoleGroup,
                ContentKind.TraitRegistry, ContentKind.Battlefield, ContentKind.Setting);
            AddKinds("심상·시너지", ContentKind.Synergy, ContentKind.StatusEffect);
            AddKinds("스킬", ContentKind.Skill);
            AddKinds("씬·프리팹", ContentKind.Scene, ContentKind.Prefab);
            AddCode();
            AddResources();
            AddTests();
            AddPool();
            AddShared();
            AddUsers();
            AddLinks("끊긴 연결", ContentLinkState.Broken, _members.Concat(_pool.SelectMany(FollowOwn)));
            AddLinks("비어 있는 값", ContentLinkState.Empty, _members.Where(IsOwn));
        }

        public ContentItem Selected { get; }

        /// <summary>내용이 있는 묶음만 보여줄 순서대로 담는다.</summary>
        public IReadOnlyList<ContentSection> Sections => _sections;

        /// <summary>캐릭터가 이 파일을 혼자 쓰는지 함께 쓰는지 알려 준다. 공용 화면도 함께 쓰면 전용으로 표시하지 않는다.</summary>
        public static string DescribeUse(ContentCatalog catalog, ContentItem item)
        {
            IReadOnlyList<ContentItem> characters = catalog.GetCharacters(item);
            string description;
            if (characters.Count == 0)
            {
                // 동작 구현이 다시 쓰는 코드는 에셋에서 이어지지 않으므로 폴더로 소속을 알린다.
                description = item.OwnerFolder.Length > 0 ? $"소속 · {item.OwnerFolder}" : "캐릭터에서 직접 연결하지 않음";
            }
            else if (characters.Count == 1)
            {
                string[] others = catalog.GetOutsideUsers(item).Select(user => user.FileName).ToArray();
                description = others.Length == 0
                    ? $"전용 · {characters[0].FileName}"
                    : $"캐릭터 1명 · {characters[0].FileName} · 다른 사용처 {string.Join(", ", others)}";
            }
            else
            {
                description = $"공유 · 캐릭터 {characters.Count}명";
            }
            return description;
        }

        /// <summary>입력하지 않은 ID와 겹친 ID를 오류로 보이지 않게 구분한다.</summary>
        public static string DescribeId(ContentCatalog catalog, ContentItem item)
        {
            string description = string.Empty;
            if (item.Id.HasValue)
            {
                int count = catalog.CountSameId(item);
                description = count > 1
                    ? $"ID {item.Id} · 같은 ID {count}개, 파일로 구분"
                    : $"ID {item.Id}";
            }
            return description;
        }

        /// <summary>소환술사와 그 출전구성은 어느 쪽을 골라도 같은 화면을 보여준다.</summary>
        private ContentItem[] FindRoots(ContentItem selected)
        {
            IEnumerable<ContentItem> related = Enumerable.Empty<ContentItem>();
            if (selected.Kind == ContentKind.Summoner)
            {
                related = _catalog.GetIncoming(selected)
                    .Select(link => _catalog.Get(link.FromGuid))
                    .Where(item => item.Kind == ContentKind.SummonerLoadout);
            }
            return new[] { selected }.Concat(related).Distinct().ToArray();
        }

        /// <summary>여러 캐릭터가 쓰는 파일은 공용 자료에 모은다. 직접 고른 항목과 그 폴더의 파일은 공유 중이어도 제자리에 둔다.</summary>
        private bool IsOwn(ContentItem item)
        {
            return _roots.Contains(item.Guid) || _rootFolders.Contains(item.OwnerFolder) || !_catalog.IsShared(item);
        }

        private IReadOnlyList<ContentItem> FollowOwn(ContentItem character)
        {
            return _catalog.Follow(new[] { character });
        }

        private void AddKinds(string title, params ContentKind[] kinds)
        {
            Add(title, _members.Where(item => kinds.Contains(item.Kind) && IsOwn(item))
                .OrderBy(item => Array.IndexOf(kinds, item.Kind))
                .Select(CreateRow));
        }

        /// <summary>이 화면의 항목을 소유한 폴더. 공용 파일의 폴더는 그 파일을 직접 골랐을 때만 펼친다.</summary>
        private HashSet<string> FindOwnerFolders()
        {
            return new HashSet<string>(_members.Where(item => item.IsDefinition && IsOwn(item))
                .Select(item => item.OwnerFolder)
                .Where(folder => folder.Length > 0));
        }

        private ContentItem[] FindFolderFiles()
        {
            HashSet<string> folders = FindOwnerFolders();
            return _catalog.Items.Where(item => folders.Contains(item.OwnerFolder))
                .OrderBy(item => item.Path, StringComparer.Ordinal)
                .ToArray();
        }

        private ContentItem[] FindCode()
        {
            return _members.Where(item => item.Kind == ContentKind.Code && IsOwn(item))
                .Concat(FindFolderFiles().Where(item => item.Kind == ContentKind.Code))
                .Distinct().ToArray();
        }

        private void AddCode()
        {
            Add("설정·실행 코드", FindCode().Select(CreateRow));
        }

        private void AddResources()
        {
            ContentItem[] used = _members.Where(item => item.Kind == ContentKind.Resource && IsOwn(item)).ToArray();
            IEnumerable<ContentItem> unused = FindFolderFiles()
                .Where(item => item.Kind == ContentKind.Resource && !_members.Contains(item));
            Add("리소스", used.Select(CreateRow)
                .Concat(unused.Select(item => new ContentRow(item, "폴더에 있지만 이 항목에서 연결하지 않음"))));
        }

        /// <summary>같은 이름의 시험 폴더, 전용 코드를 쓰는 시험, 영역 전체를 검사하는 시험을 모은다.</summary>
        private void AddTests()
        {
            HashSet<string> folders = FindOwnerFolders();
            var areas = new HashSet<string>(folders.Select(ContentFolders.GetArea));
            ContentItem[] own = _catalog.Items
                .Where(item => item.Kind == ContentKind.Test && folders.Contains(item.OwnerFolder))
                .Concat(FindCode().SelectMany(_catalog.GetIncoming)
                    .Select(link => _catalog.Get(link.FromGuid))
                    .Where(item => item.Kind == ContentKind.Test))
                .Distinct().OrderBy(item => item.Path, StringComparer.Ordinal).ToArray();
            IEnumerable<ContentItem> common = _catalog.Items
                .Where(item => item.Kind == ContentKind.Test && areas.Contains(ContentFolders.GetSharedArea(item.Path)))
                .Except(own).OrderBy(item => item.Path, StringComparer.Ordinal);
            Add("시험", own.Select(item => new ContentRow(item))
                .Concat(common.Select(item => new ContentRow(item, "같은 영역 공통"))));
        }

        /// <summary>소환수마다 유닛, 스킬과 스탯을 한 단계 아래에 보여준다. 그림과 애니메이션은 소환수를 골라서 본다.</summary>
        private void AddPool()
        {
            var rows = new List<ContentRow>();
            foreach (ContentItem character in _pool)
            {
                rows.Add(CreateRow(character));
                rows.AddRange(FollowOwn(character)
                    .Where(item => item != character && item.IsDefinition)
                    .Select(item => new ContentRow(item, DescribeUse(_catalog, item), 1)));
            }

            // 전장과 씬에서는 침략자나 소환술사가 이어진다.
            bool isSummoner = Selected.Kind == ContentKind.Summoner || Selected.Kind == ContentKind.SummonerLoadout;
            Add(isSummoner ? "소환수" : "캐릭터", rows);
        }

        private void AddShared()
        {
            Add("공용 스킬·효과·자료", _members.Concat(_pool.SelectMany(FollowOwn))
                .Distinct()
                .Where(item => !item.IsCharacter && !IsOwn(item))
                .OrderBy(item => item.Kind)
                .ThenBy(item => item.Path, StringComparer.Ordinal)
                .Select(CreateRow));
        }

        private void AddUsers()
        {
            Add("사용처", _roots.Select(_catalog.Get)
                .SelectMany(_catalog.GetIncoming)
                .Where(link => !_roots.Contains(link.FromGuid))
                .GroupBy(link => link.FromGuid)
                .Select(group => new ContentRow(
                    _catalog.Get(group.Key), string.Join(", ", group.Select(link => link.Label).Distinct()))));
        }

        private void AddLinks(string title, ContentLinkState state, IEnumerable<ContentItem> owners)
        {
            Add(title, owners.Distinct()
                .SelectMany(_catalog.GetOutgoing)
                .Where(link => link.State == state)
                .Select(link => new ContentRow(
                    _catalog.Get(link.FromGuid),
                    link.Reason == null ? link.Label : $"{link.Label}: {link.Reason}",
                    isBroken: state == ContentLinkState.Broken)));
        }

        private ContentRow CreateRow(ContentItem item)
        {
            return new ContentRow(item, DescribeUse(_catalog, item));
        }

        private void Add(string title, IEnumerable<ContentRow> rows)
        {
            ContentRow[] all = rows.ToArray();
            if (all.Length > 0)
            {
                _sections.Add(new ContentSection(title, all));
            }
        }
    }
}
