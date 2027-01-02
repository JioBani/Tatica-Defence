using System;

namespace Tatica.Editor.ContentExplorer
{
    /// <summary>탐색기에 나오는 파일 하나. ID가 겹치는 정의가 있어 GUID로 구분한다.</summary>
    public sealed class ContentItem
    {
        public ContentItem(string guid, string path, ContentKind kind, string displayName = null, int? id = null)
        {
            if (string.IsNullOrEmpty(guid))
            {
                throw new ArgumentException($"'{path}'의 GUID가 없다.", nameof(guid));
            }

            Guid = guid;
            Path = path;
            Kind = kind;
            FileName = System.IO.Path.GetFileNameWithoutExtension(path);
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? FileName : displayName.Trim();
            Id = id;
            OwnerFolder = ContentFolders.GetOwner(path);
        }

        public string Guid { get; }

        public string Path { get; }

        public ContentKind Kind { get; }

        public string FileName { get; }

        /// <summary>게임에 표시하는 이름. 없으면 파일 이름이다.</summary>
        public string DisplayName { get; }

        /// <summary>기획 ID. ID를 쓰지 않는 파일은 null이다. 0도 입력된 값 그대로 둔다.</summary>
        public int? Id { get; }

        /// <summary>이 파일을 소유한 항목 폴더. 예를 들어 'Summoners/녹서스'. 항목 폴더 밖이면 빈 문자열이다.</summary>
        public string OwnerFolder { get; }

        public bool IsDefinition => ContentKinds.IsDefinition(Kind);

        public bool IsCharacter => ContentKinds.IsCharacter(Kind);
    }
}
