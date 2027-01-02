using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Tatica.Editor.ContentExplorer
{
    /// <summary>씬과 프리팹을 열지 않고 파일 본문에서 참조와 이름을 읽는다.</summary>
    public static class ContentFileText
    {
        // Unity 기본 리소스는 파일이 아닌 예약된 GUID를 쓴다.
        private const string BuiltInGuidPrefix = "0000000000000000";

        private static readonly Regex KeyPattern = new Regex(@"^\s*(?:- )*(\w+):", RegexOptions.Compiled);
        private static readonly Regex GuidPattern = new Regex(@"guid: ([0-9a-f]{32})", RegexOptions.Compiled);
        private static readonly Regex NamespacePattern = new Regex(@"^\s*namespace\s+([\w.]+)", RegexOptions.Compiled | RegexOptions.Multiline);
        private static readonly Regex NamePattern = new Regex(@"\w+", RegexOptions.Compiled);

        /// <summary>YAML 에셋이 가리키는 GUID와 필드 이름. 같은 필드에서 같은 파일을 여러 번 가리키면 한 번만 돌려준다.</summary>
        public static IReadOnlyList<(string Field, string Guid)> ReadReferences(string text)
        {
            var references = new HashSet<(string, string)>();
            string field = string.Empty;
            using (var reader = new StringReader(text))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    Match key = KeyPattern.Match(line);
                    if (key.Success)
                    {
                        field = key.Groups[1].Value;
                    }
                    foreach (Match guid in GuidPattern.Matches(line))
                    {
                        string value = guid.Groups[1].Value;
                        if (!value.StartsWith(BuiltInGuidPrefix, StringComparison.Ordinal))
                        {
                            references.Add((field, value));
                        }
                    }
                }
            }
            return references.ToArray();
        }

        /// <summary>C# 파일이 선언한 네임스페이스. 없으면 빈 문자열이다.</summary>
        public static string ReadNamespace(string source)
        {
            return NamespacePattern.Match(source).Groups[1].Value;
        }

        /// <summary>C# 파일에 나오는 모든 이름.</summary>
        public static HashSet<string> ReadNames(string source)
        {
            var names = new HashSet<string>();
            foreach (Match name in NamePattern.Matches(source))
            {
                names.Add(name.Value);
            }
            return names;
        }
    }
}
