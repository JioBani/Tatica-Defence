using System;
using UnityEditor;

namespace Tatica.Editor.ContentExplorer
{
    /// <summary>에셋을 저장, 추가, 이동하거나 지웠을 때 알린다. 목록이 낡았는지 매번 검사하지 않으려고 쓴다.</summary>
    public sealed class ContentAssetChanges : AssetPostprocessor
    {
        public static event Action Changed;

        private static void OnPostprocessAllAssets(
            string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            if (importedAssets.Length + deletedAssets.Length + movedAssets.Length > 0)
            {
                Changed?.Invoke();
            }
        }
    }
}
