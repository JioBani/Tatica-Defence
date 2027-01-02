namespace Tatica.Editor.ContentExplorer
{
    public enum ContentLinkState
    {
        /// <summary>대상 파일이 있다.</summary>
        Connected,

        /// <summary>값을 넣지 않았다. 선택 항목일 수 있어 오류로 보지 않는다.</summary>
        Empty,

        /// <summary>값은 있지만 대상을 찾을 수 없다.</summary>
        Broken,
    }

    /// <summary>한 파일에서 다른 파일로 가는 연결 하나.</summary>
    public sealed class ContentLink
    {
        private ContentLink(string fromGuid, string label, ContentLinkState state, string toGuid, string reason)
        {
            FromGuid = fromGuid;
            Label = label;
            State = state;
            ToGuid = toGuid;
            Reason = reason;
        }

        public string FromGuid { get; }

        /// <summary>연결한 필드 이름이나 동작 키.</summary>
        public string Label { get; }

        public ContentLinkState State { get; }

        /// <summary>대상 파일의 GUID. 연결된 상태에서만 있다.</summary>
        public string ToGuid { get; }

        /// <summary>끊긴 이유. 끊긴 상태에서만 있다.</summary>
        public string Reason { get; }

        public static ContentLink Connect(string fromGuid, string label, string toGuid)
        {
            return new ContentLink(fromGuid, label, ContentLinkState.Connected, toGuid, null);
        }

        public static ContentLink LeaveEmpty(string fromGuid, string label)
        {
            return new ContentLink(fromGuid, label, ContentLinkState.Empty, null, null);
        }

        public static ContentLink Break(string fromGuid, string label, string reason)
        {
            return new ContentLink(fromGuid, label, ContentLinkState.Broken, null, reason);
        }
    }
}
