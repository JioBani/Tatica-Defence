using System;
using System.Linq;

namespace Tatica.Editor.ContentExplorer
{
    /// <summary>폴더 구조에서 파일의 소유 항목을 읽는다. 시험 폴더는 게임 폴더와 같은 모양이라 같은 이름이 나온다.</summary>
    public static class ContentFolders
    {
        public const string Game = "Assets/Game/";
        public const string Scenes = "Assets/Scenes/";
        public const string Tests = "Assets/Tests/Editor/";

        private static readonly string[] Areas = { "Summoners", "Summons", "Skills", "Synergies", "Invaders" };

        /// <summary>'Summoners/녹서스'처럼 항목을 소유한 폴더. 항목 폴더 밖이면 빈 문자열이다.</summary>
        public static string GetOwner(string path)
        {
            string[] parts = GetParts(path);
            bool isOwned = parts.Length >= 3 && Areas.Contains(parts[0]);
            return isOwned ? $"{parts[0]}/{parts[1]}" : string.Empty;
        }

        /// <summary>항목 여러 개를 함께 다루는 파일의 영역. 예를 들어 'Summoners' 바로 아래의 공통 시험이 해당한다.</summary>
        public static string GetSharedArea(string path)
        {
            string[] parts = GetParts(path);
            bool isShared = parts.Length == 2 && Areas.Contains(parts[0]);
            return isShared ? parts[0] : string.Empty;
        }

        public static string GetArea(string ownerFolder)
        {
            return ownerFolder.Split('/')[0];
        }

        private static string[] GetParts(string path)
        {
            string root = new[] { Game, Tests }.FirstOrDefault(each => path.StartsWith(each, StringComparison.Ordinal));
            return root == null ? Array.Empty<string>() : path.Substring(root.Length).Split('/');
        }
    }
}
