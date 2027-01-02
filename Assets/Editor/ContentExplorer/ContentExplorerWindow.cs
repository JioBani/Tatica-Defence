using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tatica.Editor.ContentExplorer
{
    /// <summary>콘텐츠 탐색기 창. 화면은 ContentExplorerView가 그리고, 여기서는 에디터 선택과 프로젝트 변경을 잇는다.</summary>
    public sealed class ContentExplorerWindow : EditorWindow
    {
        private const string AssetMenu = "Assets/콘텐츠 탐색기에서 보기";

        /// <summary>한 번에 여러 파일이 바뀌는 동안 기다렸다가 한 번만 다시 읽는다.</summary>
        private const long RefreshDelayMilliseconds = 300;

        // 스크립트를 다시 컴파일해도 보던 항목을 유지한다.
        [SerializeField] private string selectedGuid;

        private ContentExplorerView _view;
        private IVisualElementScheduledItem _refresh;
        private bool _isRefreshPending;

        [MenuItem("Tools/콘텐츠 탐색기")]
        public static void ShowWindow()
        {
            GetWindow<ContentExplorerWindow>("콘텐츠 탐색기");
        }

        [MenuItem(AssetMenu)]
        private static void ShowSelectedAsset()
        {
            var window = GetWindow<ContentExplorerWindow>("콘텐츠 탐색기");
            window.Open(Selection.assetGUIDs[0]);
        }

        [MenuItem(AssetMenu, true)]
        private static bool CanShowSelectedAsset()
        {
            return Selection.assetGUIDs.Length == 1;
        }

        private void OnEnable()
        {
            ContentAssetChanges.Changed += RequestRefresh;
            EditorApplication.playModeStateChanged += HandlePlayModeChanged;
        }

        private void OnDisable()
        {
            ContentAssetChanges.Changed -= RequestRefresh;
            EditorApplication.playModeStateChanged -= HandlePlayModeChanged;
            if (_view != null)
            {
                selectedGuid = _view.SelectedGuid;
            }
        }

        private void CreateGUI()
        {
            _view = new ContentExplorerView(ContentCatalogBuilder.Build);
            _view.FilePicked += SelectFile;
            _view.SourceOpened += OpenSource;
            rootVisualElement.Add(_view);
            _view.Open(selectedGuid);
            RequestRefresh();
        }

        private void Open(string guid)
        {
            selectedGuid = guid;

            // 새로 연 창은 CreateGUI에서 선택을 반영한다.
            _view?.Open(guid);
        }

        /// <summary>창이 가려져 있으면 다시 보일 때 읽는다. 플레이할 때마다 창이 다시 만들어져도 진입을 늦추지 않도록 플레이 중에는 미룬다.</summary>
        private void RequestRefresh()
        {
            _isRefreshPending = EditorApplication.isPlayingOrWillChangePlaymode;
            if (_view != null && !_isRefreshPending)
            {
                _refresh?.Pause();
                _refresh = _view.schedule.Execute(_view.Refresh).StartingIn(RefreshDelayMilliseconds);
            }
        }

        private void HandlePlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredEditMode && _isRefreshPending)
            {
                RequestRefresh();
            }
        }

        private static void SelectFile(ContentItem item)
        {
            Object asset = AssetDatabase.LoadMainAssetAtPath(item.Path);
            if (asset == null)
            {
                Debug.LogError($"[콘텐츠 탐색기] '{item.Path}'를 열 수 없다. 파일이 지워졌거나 스크립트가 없다.");
            }
            else
            {
                Selection.activeObject = asset;
                EditorGUIUtility.PingObject(asset);
            }
        }

        private static void OpenSource(ContentItem item)
        {
            AssetDatabase.OpenAsset(AssetDatabase.LoadMainAssetAtPath(item.Path));
        }
    }
}
