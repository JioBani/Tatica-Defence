using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tatica.Editor.ContentExplorer
{
    /// <summary>왼쪽에서 정의를 찾고 오른쪽에서 이어지는 파일을 보는 화면. 프로젝트를 고치지 않는다.</summary>
    public sealed class ContentExplorerView : VisualElement
    {
        private const int ResultHeight = 38;
        private const int IndentWidth = 18;

        private static readonly Color BrokenColor = new Color(0.9f, 0.35f, 0.3f);

        private readonly Func<ContentCatalog> _buildCatalog;
        private readonly ToolbarSearch _search;
        private readonly ListView _results;
        private readonly ScrollView _overview;

        /// <summary>접어 둔 묶음의 제목. 다시 읽거나 다른 항목으로 옮겨도 접힌 채로 둔다.</summary>
        private readonly HashSet<string> _closedSections = new HashSet<string>();

        private ContentCatalog _catalog;
        private string _selectedGuid;

        /// <param name="buildCatalog">목록을 새로 만든다. Refresh를 부를 때만 실행한다.</param>
        public ContentExplorerView(Func<ContentCatalog> buildCatalog)
        {
            _buildCatalog = buildCatalog ?? throw new ArgumentNullException(nameof(buildCatalog));
            style.flexGrow = 1;

            _search = new ToolbarSearch(ShowResults, Refresh);
            Add(_search);

            _results = new ListView
            {
                fixedItemHeight = ResultHeight,
                selectionType = SelectionType.Single,
                makeItem = () => new Label { style = { whiteSpace = WhiteSpace.Normal, paddingLeft = 4 } },
                bindItem = (element, index) => ((Label)element).text = Describe((ContentItem)_results.itemsSource[index]),
            };
            _results.style.flexGrow = 1;
            _results.selectionChanged += HandleResultSelected;
            _overview = new ScrollView();

            var panes = new TwoPaneSplitView(0, 280, TwoPaneSplitViewOrientation.Horizontal);
            panes.Add(_results);
            panes.Add(_overview);
            panes.style.flexGrow = 1;
            Add(panes);
        }

        /// <summary>프로젝트 창에서 이 파일을 보여 달라는 요청.</summary>
        public event Action<ContentItem> FilePicked;

        /// <summary>코드 편집기로 이 파일을 열어 달라는 요청.</summary>
        public event Action<ContentItem> SourceOpened;

        public string SelectedGuid => _selectedGuid;

        /// <summary>현재 보여주는 항목. 고르지 않았거나 찾지 못했으면 null이다.</summary>
        public ContentOverview Overview { get; private set; }

        public IReadOnlyList<ContentItem> Results { get; private set; } = Array.Empty<ContentItem>();

        /// <summary>프로젝트를 다시 읽고 보던 항목과 위치를 유지한다.</summary>
        public void Refresh()
        {
            Vector2 position = _overview.scrollOffset;
            _catalog = _buildCatalog();
            ShowResults();
            ShowOverview();

            // 새 내용의 높이가 정해진 뒤라야 위치를 되돌릴 수 있다.
            _overview.schedule.Execute(() => _overview.scrollOffset = position);
        }

        public void Search(string text)
        {
            _search.Text = text;
            ShowResults();
        }

        /// <summary>한 항목의 화면으로 이동한다. 목록에 없는 파일이면 그 사실을 표시한다.</summary>
        public void Open(string guid)
        {
            // 목록의 선택이 남으면 같은 항목을 다시 눌러도 선택 변경이 오지 않아 되돌아갈 수 없다.
            _results.ClearSelection();
            Show(guid);
        }

        /// <summary>왼쪽 목록에서 고른 것과 같은 경로로 항목을 연다.</summary>
        public void Select(int resultIndex)
        {
            _results.SetSelection(resultIndex);
        }

        private void Show(string guid)
        {
            _selectedGuid = guid;
            ShowOverview();
        }

        private void ShowResults()
        {
            if (_catalog != null)
            {
                Results = _catalog.Search(_search.Text);
                _results.itemsSource = Results.ToList();
                _results.ClearSelection();
                _results.Rebuild();
            }
        }

        private void HandleResultSelected(IEnumerable<object> selected)
        {
            if (selected.FirstOrDefault() is ContentItem item)
            {
                Show(item.Guid);
            }
        }

        private void ShowOverview()
        {
            Overview = null;
            _overview.Clear();
            if (_catalog == null)
            {
                _overview.Add(new Label("아직 프로젝트를 읽지 않았다. 플레이 중이면 편집 모드로 돌아온 뒤 읽는다."));
            }
            else if (string.IsNullOrEmpty(_selectedGuid))
            {
                _overview.Add(new Label("왼쪽에서 ID나 이름으로 정의를 찾아 고른다."));
            }
            else if (!_catalog.TryGet(_selectedGuid, out ContentItem item))
            {
                _overview.Add(new Label("고른 파일이 지워졌거나 게임 콘텐츠와 연결되어 있지 않다."));
            }
            else
            {
                Overview = new ContentOverview(_catalog, item);
                _overview.Add(CreateHeader(item));
                foreach (ContentSection section in Overview.Sections)
                {
                    _overview.Add(CreateSection(section));
                }
            }
            _overview.scrollOffset = Vector2.zero;
        }

        private string Describe(ContentItem item)
        {
            string id = ContentOverview.DescribeId(_catalog, item);
            string detail = id.Length == 0 ? ContentKinds.GetLabel(item.Kind) : $"{ContentKinds.GetLabel(item.Kind)} · {id}";
            return $"{item.DisplayName} ({item.FileName})\n{detail}";
        }

        private VisualElement CreateHeader(ContentItem item)
        {
            var header = new VisualElement { style = { paddingLeft = 6, paddingTop = 6, paddingBottom = 6 } };
            var title = new Label(Describe(item)) { style = { unityFontStyleAndWeight = FontStyle.Bold } };
            header.Add(title);
            header.Add(new Label($"{ContentOverview.DescribeUse(_catalog, item)}\n{item.Path}")
            {
                style = { whiteSpace = WhiteSpace.Normal },
            });
            return header;
        }

        private VisualElement CreateSection(ContentSection section)
        {
            var foldout = new Foldout
            {
                text = $"{section.Title} ({section.Rows.Count})",
                value = !_closedSections.Contains(section.Title),
            };
            foldout.RegisterValueChangedCallback(change =>
            {
                if (change.newValue)
                {
                    _closedSections.Remove(section.Title);
                }
                else
                {
                    _closedSections.Add(section.Title);
                }
            });
            foreach (ContentRow row in section.Rows)
            {
                foldout.Add(CreateRow(row));
            }
            return foldout;
        }

        private VisualElement CreateRow(ContentRow row)
        {
            var line = new VisualElement
            {
                style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, paddingLeft = row.Depth * IndentWidth },
            };

            var file = new Button(() => FilePicked?.Invoke(row.Item))
            {
                text = $"[{ContentKinds.GetLabel(row.Item.Kind)}] {row.Item.FileName}",
                tooltip = row.Item.Path,
            };
            line.Add(file);

            bool isCode = row.Item.Kind == ContentKind.Code || row.Item.Kind == ContentKind.Test;
            line.Add(isCode
                ? new Button(() => SourceOpened?.Invoke(row.Item)) { text = "열기" }
                : new Button(() => Open(row.Item.Guid)) { text = "이어 보기" });

            var note = new Label(row.Note) { style = { whiteSpace = WhiteSpace.Normal, flexShrink = 1 } };
            if (row.IsBroken)
            {
                note.style.color = BrokenColor;
            }
            line.Add(note);
            return line;
        }

        /// <summary>검색어 입력과 수동 새로 고침.</summary>
        private sealed class ToolbarSearch : VisualElement
        {
            private readonly TextField _text;

            public ToolbarSearch(Action changed, Action refresh)
            {
                style.flexDirection = FlexDirection.Row;
                _text = new TextField("ID·이름") { style = { flexGrow = 1 } };
                _text.RegisterValueChangedCallback(_ => changed());
                Add(_text);
                Add(new Button(refresh) { text = "새로 고침" });
            }

            public string Text
            {
                get => _text.value;
                set => _text.SetValueWithoutNotify(value);
            }
        }
    }
}
