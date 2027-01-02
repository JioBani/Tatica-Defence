using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Tatica.Editor.ContentExplorer
{
    /// <summary>한 시점의 콘텐츠와 연결 목록. 만든 뒤에는 바뀌지 않으며 프로젝트가 바뀌면 새로 만든다.</summary>
    public sealed class ContentCatalog
    {
        private static readonly IReadOnlyList<ContentLink> NoLinks = Array.Empty<ContentLink>();
        private static readonly IReadOnlyList<ContentItem> NoItems = Array.Empty<ContentItem>();

        private readonly Dictionary<string, ContentItem> _items;
        private readonly Dictionary<string, List<ContentLink>> _outgoing;
        private readonly Dictionary<string, List<ContentLink>> _incoming;
        private readonly Dictionary<string, List<ContentItem>> _characters = new Dictionary<string, List<ContentItem>>();

        public ContentCatalog(IEnumerable<ContentItem> items, IEnumerable<ContentLink> links)
        {
            _items = items.ToDictionary(item => item.Guid);
            ContentLink[] all = links.ToArray();
            foreach (ContentLink link in all)
            {
                RequireItem(link.FromGuid, link);
                if (link.State == ContentLinkState.Connected)
                {
                    RequireItem(link.ToGuid, link);
                }
            }

            _outgoing = all.GroupBy(link => link.FromGuid).ToDictionary(group => group.Key, group => group.ToList());
            _incoming = all.Where(link => link.State == ContentLinkState.Connected)
                .GroupBy(link => link.ToGuid).ToDictionary(group => group.Key, group => group.ToList());
            RecordCharacters();
        }

        public IEnumerable<ContentItem> Items => _items.Values;

        public IEnumerable<ContentLink> BrokenLinks =>
            _outgoing.Values.SelectMany(links => links).Where(link => link.State == ContentLinkState.Broken);

        public bool TryGet(string guid, out ContentItem item)
        {
            item = null;
            return !string.IsNullOrEmpty(guid) && _items.TryGetValue(guid, out item);
        }

        public ContentItem Get(string guid)
        {
            if (!TryGet(guid, out ContentItem item))
            {
                throw new KeyNotFoundException($"탐색 목록에 GUID '{guid}'가 없다.");
            }
            return item;
        }

        /// <summary>이 파일이 가리키는 연결. 비었거나 끊긴 것도 포함한다.</summary>
        public IReadOnlyList<ContentLink> GetOutgoing(ContentItem item)
        {
            return _outgoing.TryGetValue(item.Guid, out List<ContentLink> links) ? links : NoLinks;
        }

        /// <summary>이 파일을 사용하는 연결.</summary>
        public IReadOnlyList<ContentLink> GetIncoming(ContentItem item)
        {
            return _incoming.TryGetValue(item.Guid, out List<ContentLink> links) ? links : NoLinks;
        }

        /// <summary>이 파일을 사용하는 캐릭터. 둘 이상이면 공유다.</summary>
        public IReadOnlyList<ContentItem> GetCharacters(ContentItem item)
        {
            return _characters.TryGetValue(item.Guid, out List<ContentItem> characters) ? characters : NoItems;
        }

        /// <summary>어느 캐릭터에도 속하지 않으면서 이 파일을 쓰는 씬, 프리팹과 에셋. 예를 들어 초상화를 기본 그림으로 쓰는 공용 UI가 나온다.</summary>
        public IReadOnlyList<ContentItem> GetOutsideUsers(ContentItem item)
        {
            return GetIncoming(item).Select(link => _items[link.FromGuid]).Distinct()
                .Where(user => user.Kind != ContentKind.Code && user.Kind != ContentKind.Test && GetCharacters(user).Count == 0)
                .ToArray();
        }

        public bool IsShared(ContentItem item)
        {
            return GetCharacters(item).Count > 1;
        }

        /// <summary>같은 역할에서 같은 ID를 쓰는 항목 수. ID가 없으면 0이다.</summary>
        public int CountSameId(ContentItem item)
        {
            return item.Id.HasValue
                ? _items.Values.Count(other => other.Kind == item.Kind && other.Id == item.Id)
                : 0;
        }

        /// <summary>시작 항목과 거기서 이어지는 파일을 가까운 순서로 모은다. 다른 캐릭터와 코드는 포함하되 그 안으로 들어가지 않는다.</summary>
        public IReadOnlyList<ContentItem> Follow(IEnumerable<ContentItem> starts)
        {
            var found = new List<ContentItem>();
            var visited = new HashSet<string>();
            var pending = new Queue<ContentItem>();
            foreach (ContentItem start in starts)
            {
                if (visited.Add(start.Guid))
                {
                    found.Add(start);
                    pending.Enqueue(start);
                }
            }

            while (pending.Count > 0)
            {
                foreach (ContentLink link in GetOutgoing(pending.Dequeue()))
                {
                    if (link.State == ContentLinkState.Connected && visited.Add(link.ToGuid))
                    {
                        ContentItem next = _items[link.ToGuid];
                        found.Add(next);
                        if (!next.IsCharacter && next.Kind != ContentKind.Code)
                        {
                            pending.Enqueue(next);
                        }
                    }
                }
            }
            return found;
        }

        /// <summary>정의를 ID, 표시 이름, 파일 이름이나 GUID로 찾는다. 검색어가 비어 있으면 모든 정의를 돌려준다.</summary>
        public IReadOnlyList<ContentItem> Search(string text)
        {
            string query = (text ?? string.Empty).Trim();
            bool isNumber = int.TryParse(query, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id);
            return _items.Values
                .Where(item => item.IsDefinition)
                .Where(item => query.Length == 0
                    || (isNumber && item.Id == id)
                    || Contains(item.DisplayName, query)
                    || Contains(item.FileName, query)
                    || string.Equals(item.Guid, query, StringComparison.OrdinalIgnoreCase))
                .OrderBy(item => isNumber && item.Id != id)
                .ThenBy(item => item.Kind)
                .ThenBy(item => item.Path, StringComparer.Ordinal)
                .ToArray();
        }

        private static bool Contains(string source, string query)
        {
            return source.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void RequireItem(string guid, ContentLink link)
        {
            if (!_items.ContainsKey(guid))
            {
                throw new ArgumentException($"연결 '{link.Label}'이 목록에 없는 파일 '{guid}'를 가리킨다.");
            }
        }

        private void RecordCharacters()
        {
            foreach (ContentItem character in _items.Values.Where(item => item.IsCharacter).ToArray())
            {
                foreach (ContentItem used in Follow(new[] { character }))
                {
                    // 소환술사의 소환수 목록에 있는 다른 캐릭터는 자기 파일의 주인으로 남는다.
                    if (used == character || !used.IsCharacter)
                    {
                        if (!_characters.TryGetValue(used.Guid, out List<ContentItem> characters))
                        {
                            characters = new List<ContentItem>();
                            _characters.Add(used.Guid, characters);
                        }
                        characters.Add(character);
                    }
                }
            }
        }
    }
}
