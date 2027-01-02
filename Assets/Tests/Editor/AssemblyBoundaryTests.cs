using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Compilation;
using CompiledAssembly = UnityEditor.Compilation.Assembly;

namespace Tatica.Tests.Editor
{
    /// <summary>
    /// 이관한 파일의 어셈블리 소속과 참조 방향을 검사한다.
    /// asmref가 빠진 파일도 찾도록 소속은 경로에서 먼저 계산한 뒤 Unity의 실제 컴파일 목록과 대조한다.
    /// </summary>
    public class AssemblyBoundaryTests
    {
        private const string Values = "Tatica.Battle.Values";
        private const string Contracts = "Tatica.Battle.Contracts";
        private const string Domain = "Tatica.Battle.Domain";
        private const string Application = "Tatica.Battle.Application";
        private const string DomainTests = "Tatica.Battle.Domain.Tests";
        private const string Content = "Tatica.Content";
        private const string ContentUnity = "Tatica.Content.Unity";
        private const string Shared = "Tatica.Shared";
        private const string SharedUnity = "Tatica.Shared.Unity";
        private const string Abilities = "Tatica.Battle.Abilities";
        private const string AbilitiesUnity = "Tatica.Battle.Abilities.Unity";
        private const string BattleUnity = "Tatica.Battle.Unity";
        private const string GameFlowUnity = "Tatica.GameFlow.Unity";
        private const string Bootstrap = "Tatica.Bootstrap";
        private const string EditorTools = "Tatica.Editor";
        private const string QaEditor = "Tatica.Qa.Editor";
        private const string EditorTests = "Tatica.Tests.Editor";

        private static readonly string[] PureAssemblies = { Values, Contracts, Domain, Application, Content, Shared, Abilities };

        private static readonly string[] EngineAssemblies =
        {
            ContentUnity, SharedUnity, AbilitiesUnity, BattleUnity, GameFlowUnity, Bootstrap,
        };

        /// <summary>플레이어에 들어가지 않는 어셈블리.</summary>
        private static readonly string[] EditorAssemblies = { DomainTests, EditorTools, QaEditor, EditorTests };

        /// <summary>시험이 아닌 에디터 도구. 시험 실행기를 쓰지 않아야 한다.</summary>
        private static readonly string[] EditorToolAssemblies = { EditorTools, QaEditor };

        private static readonly string[] ProjectFolders = { "Assets/Game", "Assets/Editor", "Assets/QA", "Assets/Tests" };

        // 직접 관리하지 않는 플러그인 소스는 Unity 기본 어셈블리에 둔다.
        private static readonly string[] ExternalFolders = { "Assets/Plugins/" };

        // 에디터 전용 어셈블리에는 Unity가 설정과 상관없이 붙인다. 도구가 실제로 쓰는지는 컴파일된 DLL에서 확인한다.
        private static readonly string[] TestFrameworkAssemblies = { "UnityEngine.TestRunner", "UnityEditor.TestRunner" };

        // 엔진을 참조하는 어셈블리에는 Unity가 설정과 상관없이 붙인다. 실제로 쓰는지는 컴파일된 DLL에서 확인한다.
        private static readonly string[] ImplicitUnityAssemblies = { "UnityEngine.UI", "UnityEditor.UI" };

        // 화면과 연출이 있는 어셈블리만 직접 지정한다. 다른 경계 어셈블리로 번지면 실패한다.
        private static readonly Dictionary<string, string[]> AllowedPackages = new Dictionary<string, string[]>
        {
            [SharedUnity] = new[] { "UniTask", "UnityEngine.UI" },
            [BattleUnity] = new[] { "UniTask", "UnityEngine.UI", "Unity.TextMeshPro", "Unity.InputSystem" },
            [QaEditor] = new[] { "UniTask", "UnityEngine.UI", "MCPForUnity.Editor" },
            [EditorTests] = new[] { "UniTask", "UnityEngine.UI", "Unity.TextMeshPro" },
        };

        private static readonly Dictionary<string, string[]> AllowedPlugins = new Dictionary<string, string[]>
        {
            [DomainTests] = new[] { "nunit.framework.dll" },
            [SharedUnity] = new[] { "DOTween.dll" },
            [BattleUnity] = new[] { "DOTween.dll" },
            [QaEditor] = new[] { "Newtonsoft.Json.dll" },
            [EditorTests] = new[] { "nunit.framework.dll", "Newtonsoft.Json.dll", "Mono.Cecil.dll" },
        };

        private static readonly Dictionary<string, string[]> AllowedReferences = new Dictionary<string, string[]>
        {
            [Values] = new string[0],
            [Contracts] = new[] { Values, Content },
            [Domain] = new[] { Values, Content },
            [Application] = new[] { Domain, Contracts, Values, Content },
            [DomainTests] = new[] { Domain, Values, Content },
            [Content] = new string[0],
            [ContentUnity] = new[] { Content, SharedUnity },
            [Shared] = new string[0],
            [SharedUnity] = new[] { Shared },
            [Abilities] = new[] { Contracts, Values, Content },
            [AbilitiesUnity] = new[] { Abilities, Contracts, Content, ContentUnity },
            // 화면과 Unity 연결부는 규칙의 구현을 모르고 계약만 쓴다. 구현을 고르고 잇는 곳은 Bootstrap뿐이다.
            [BattleUnity] = new[] { Contracts, Values, Content, ContentUnity, Shared, SharedUnity },
            [GameFlowUnity] = new[] { Contracts, Values },
            [Bootstrap] = new[]
            {
                Abilities, AbilitiesUnity, Application, BattleUnity, Contracts, Values, Content, ContentUnity, Shared, SharedUnity,
            },
            [EditorTools] = new[] { Bootstrap, BattleUnity, Contracts, Content, ContentUnity, SharedUnity },
            [QaEditor] = new[] { BattleUnity, Contracts, Values, Content, ContentUnity, Shared, SharedUnity },
            [EditorTests] = new[]
            {
                EditorTools, QaEditor, Bootstrap, BattleUnity, GameFlowUnity, Application, Contracts, Values, Content, ContentUnity,
                Shared, SharedUnity,
            },
        };

        [TestCase(AssembliesType.Editor)]
        [TestCase(AssembliesType.PlayerWithoutTestAssemblies)]
        public void SourceFiles_MigratedFolders_BelongToExpectedAssembly(AssembliesType type)
        {
            Dictionary<string, string> actualOwners = CompilationPipeline.GetAssemblies(type)
                .SelectMany(assembly => assembly.sourceFiles.Select(path => (path: path.Replace('\\', '/'), assembly.name)))
                .ToDictionary(source => source.path, source => source.name);
            string[] files = ProjectFolders.SelectMany(folder => FindFiles(folder, "*.cs")).ToArray();
            Assert.That(files, Is.Not.Empty);

            var violations = new List<string>();
            foreach (string path in files)
            {
                string expected = FindExpectedOwner(path);
                actualOwners.TryGetValue(path, out string actual);
                if (expected == null)
                {
                    violations.Add($"{path}: 경로에 맞는 소속 규칙이 없음, 실제 {actual ?? "없음"}");
                    continue;
                }

                if (EditorAssemblies.Contains(expected) && type != AssembliesType.Editor)
                {
                    expected = null;
                }
                if (actual != expected)
                {
                    violations.Add($"{path}: 예상 {expected ?? "없음"}, 실제 {actual ?? "없음"}");
                }
            }

            // 다른 폴더의 파일이 경계 어셈블리에 섞인 경우도 찾는다.
            violations.AddRange(actualOwners
                .Where(source => AllowedReferences.ContainsKey(source.Value) && !files.Contains(source.Key))
                .Select(source => $"{source.Key}: 프로젝트 폴더 밖의 파일이 {source.Value}에 포함됨"));

            // 어셈블리 정의가 없는 폴더에 새 소스를 두면 기본 어셈블리로 들어가 참조 방향을 막지 못한다.
            violations.AddRange(actualOwners
                .Where(source => source.Value.StartsWith("Assembly-CSharp", StringComparison.Ordinal)
                    && !ExternalFolders.Any(folder => source.Key.StartsWith(folder, StringComparison.Ordinal)))
                .Select(source => $"{source.Key}: 기본 어셈블리에 남은 프로젝트 소스"));

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [TestCase(AssembliesType.Editor)]
        [TestCase(AssembliesType.PlayerWithoutTestAssemblies)]
        public void References_BoundaryAssemblies_FollowAllowedDirection(AssembliesType type)
        {
            CompiledAssembly[] assemblies = CompilationPipeline.GetAssemblies(type);
            var violations = new List<string>();

            foreach (CompiledAssembly assembly in assemblies)
            {
                string[] references = assembly.assemblyReferences.Select(reference => reference.name).ToArray();
                if (AllowedReferences.TryGetValue(assembly.name, out string[] allowed))
                {
                    IEnumerable<string> expected = allowed.Concat(FindAllowed(AllowedPackages, assembly.name));
                    if (EditorAssemblies.Contains(assembly.name))
                    {
                        expected = expected.Concat(TestFrameworkAssemblies);
                    }
                    if (UsesEngine(assembly.name))
                    {
                        expected = expected.Concat(ImplicitUnityAssemblies);
                    }
                    violations.AddRange(references.Except(expected)
                        .Select(reference => $"{assembly.name} → {reference}"));
                }
                else
                {
                    // 기본 어셈블리와 외부 패키지는 프로젝트 코드를 볼 수 없다.
                    violations.AddRange(references.Where(AllowedReferences.ContainsKey)
                        .Select(reference => $"{assembly.name} → {reference}"));
                }

                if (PureAssemblies.Contains(assembly.name))
                {
                    violations.AddRange(assembly.compiledAssemblyReferences.Where(IsEngineOrPlugin)
                        .Select(path => $"{assembly.name} → {path}"));
                }
            }

            string[] names = assemblies.Select(assembly => assembly.name).ToArray();
            Assert.That(PureAssemblies.Concat(EngineAssemblies), Is.SubsetOf(names), "컴파일 목록에 없는 경계 어셈블리가 있다.");
            Assert.That(names.Intersect(EditorAssemblies),
                Is.EquivalentTo(type == AssembliesType.Editor ? EditorAssemblies : new string[0]), "에디터 전용 어셈블리");
            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        /// <summary>참조 설정과 별개로 실제 DLL이 쓰는 어셈블리를 확인한다.</summary>
        [Test]
        public void CompiledCode_PureAssemblies_UsesOnlyAllowedAssemblies([ValueSource(nameof(PureAssemblies))] string name)
        {
            Assert.That(FindUsedAssemblies(name).Except(AllowedReferences[name]), Is.Empty);
        }

        [Test]
        public void CompiledCode_EngineAssemblies_UsesOnlyEngineAndAllowedAssemblies(
            [ValueSource(nameof(EngineAssemblies))] string name)
        {
            Assert.That(FindUnexpectedAssemblies(name, "UnityEngine"), Is.Empty);
        }

        [Test]
        public void CompiledCode_EditorTools_DoesNotUseTestAssemblies(
            [ValueSource(nameof(EditorToolAssemblies))] string name)
        {
            Assert.That(FindUnexpectedAssemblies(name, "UnityEngine", "UnityEditor"), Is.Empty);
        }

        /// <summary>허용한 참조와 지정한 Unity 기본 모듈을 빼고 DLL이 쓰는 어셈블리.</summary>
        private static string[] FindUnexpectedAssemblies(string name, params string[] unityRoots)
        {
            return FindUsedAssemblies(name)
                .Except(AllowedReferences[name])
                .Except(FindAllowed(AllowedPackages, name))
                .Except(FindAllowed(AllowedPlugins, name).Select(Path.GetFileNameWithoutExtension))
                .Where(reference => !unityRoots.Any(root => reference == root
                    || (reference.StartsWith(root + ".", StringComparison.Ordinal)
                        && reference.EndsWith("Module", StringComparison.Ordinal))))
                .ToArray();
        }

        [Test]
        public void PublicSurface_Application_DoesNotExposeDomainTypes()
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
                | BindingFlags.Static | BindingFlags.DeclaredOnly;
            var exposed = new List<string>();

            foreach (Type type in Load(Application).GetExportedTypes())
            {
                Add(type, "상속·계약", type.GetInterfaces().Append(type.BaseType));
                foreach (MethodBase method in type.GetMembers(flags).OfType<MethodBase>()
                    .Where(method => method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly))
                {
                    Add(type, method.Name, method.GetParameters().Select(parameter => parameter.ParameterType));
                    if (method is MethodInfo function)
                    {
                        Add(type, method.Name, new[] { function.ReturnType });
                    }
                }
                foreach (FieldInfo field in type.GetFields(flags)
                    .Where(field => field.IsPublic || field.IsFamily || field.IsFamilyOrAssembly))
                {
                    Add(type, field.Name, new[] { field.FieldType });
                }
            }

            Assert.That(exposed, Is.Empty, string.Join(Environment.NewLine, exposed));

            void Add(Type owner, string member, IEnumerable<Type> types)
            {
                exposed.AddRange(types.Where(type => type != null).SelectMany(Flatten)
                    .Where(type => type.Assembly.GetName().Name == Domain)
                    .Select(type => $"{owner.FullName}.{member}: {type.FullName}"));
            }
        }

        [Test]
        public void Settings_AssemblyDefinitions_MatchBoundaryRules()
        {
            string[] definitions = FindFiles("Assets", "*.asmdef").ToArray();
            Assert.That(definitions, Is.EquivalentTo(AllowedReferences.Keys
                .Select(name => $"Assets/Game/Assemblies/{name}/{name}.asmdef")));

            foreach (string path in definitions)
            {
                JObject settings = JObject.Parse(File.ReadAllText(path));
                string name = Path.GetFileNameWithoutExtension(path);
                bool isEditorOnly = EditorAssemblies.Contains(name);

                Assert.That((string)settings["name"], Is.EqualTo(name), path);
                Assert.That((bool)settings["noEngineReferences"], Is.EqualTo(!UsesEngine(name)), path + ": 엔진 참조");
                Assert.That((bool)settings["overrideReferences"], Is.True, path + ": 플러그인 직접 지정");
                Assert.That((bool)settings["autoReferenced"], Is.False, path + ": 자동 참조");
                Assert.That(settings["precompiledReferences"].Values<string>(),
                    Is.EqualTo(FindAllowed(AllowedPlugins, name)), path + ": 플러그인");
                Assert.That(settings["includePlatforms"].Values<string>(),
                    Is.EqualTo(isEditorOnly ? new[] { "Editor" } : new string[0]), path + ": 플랫폼");

                foreach (string reference in settings["references"].Values<string>())
                {
                    AssertResolvableGuid(path, reference);
                }
            }

            foreach (string path in FindFiles("Assets", "*.asmref"))
            {
                AssertResolvableGuid(path, (string)JObject.Parse(File.ReadAllText(path))["reference"]);
            }
        }

        private static string[] FindAllowed(Dictionary<string, string[]> exceptions, string name)
        {
            return exceptions.TryGetValue(name, out string[] allowed) ? allowed : new string[0];
        }

        /// <summary>엔진 없이 도는 것은 순수 어셈블리와 그 시험뿐이다.</summary>
        private static bool UsesEngine(string name)
        {
            return !PureAssemblies.Contains(name) && name != DomainTests;
        }

        private static string FindExpectedOwner(string path)
        {
            if (Regex.IsMatch(path, "^Assets/Tests/Editor/Battle/[^/]+/Domain/"))
            {
                return DomainTests;
            }

            if (path.StartsWith("Assets/Tests/Editor/", StringComparison.Ordinal))
            {
                return EditorTests;
            }

            if (path.StartsWith("Assets/Editor/", StringComparison.Ordinal))
            {
                return EditorTools;
            }

            if (path.StartsWith("Assets/QA/Editor/", StringComparison.Ordinal))
            {
                return QaEditor;
            }

            if (path.StartsWith("Assets/Game/GameFlow/Infrastructure/", StringComparison.Ordinal))
            {
                return GameFlowUnity;
            }

            if (path.StartsWith("Assets/Game/Content/", StringComparison.Ordinal))
            {
                return path.Contains("/Infrastructure/") ? ContentUnity : Content;
            }

            if (path.StartsWith("Assets/Game/Shared/", StringComparison.Ordinal))
            {
                return path.StartsWith("Assets/Game/Shared/Infrastructure/", StringComparison.Ordinal) ? SharedUnity : Shared;
            }

            if (path.StartsWith("Assets/Game/Battle/Bootstrap/", StringComparison.Ordinal))
            {
                return Bootstrap;
            }

            // 여러 능력이 함께 쓰는 순수 구성 요소.
            if (path.StartsWith("Assets/Game/Battle/Effects/Components/", StringComparison.Ordinal))
            {
                return Abilities;
            }

            Match abilityLayer = Regex.Match(path,
                "^Assets/Game/(?:(?:Skills|Synergies)/[^/]+|Summoners/[^/]+/Synergy)/(?:(Domain|Application)|Infrastructure|Presentation)/");
            if (abilityLayer.Success)
            {
                return abilityLayer.Groups[1].Success ? Abilities : AbilitiesUnity;
            }

            if (Regex.IsMatch(path, "^Assets/Game/Battle/[^/]+/(Infrastructure|Presentation)/"))
            {
                return BattleUnity;
            }

            Match layer = Regex.Match(path, "^Assets/Game/Battle/[^/]+/(Domain|Application)/(Contracts/)?");
            if (!layer.Success)
            {
                return null;
            }

            bool isContract = layer.Groups[2].Success;
            return layer.Groups[1].Value == "Domain"
                ? isContract ? Values : Domain
                : isContract ? Contracts : Application;
        }

        /// <summary>DLL이 쓰는 어셈블리 중 기본 라이브러리를 뺀 목록.</summary>
        private static IEnumerable<string> FindUsedAssemblies(string name)
        {
            return Load(name).GetReferencedAssemblies()
                .Select(reference => reference.Name)
                .Where(reference => reference != "netstandard" && reference != "mscorlib"
                    && reference != "System" && !reference.StartsWith("System.", StringComparison.Ordinal));
        }

        private static IEnumerable<string> FindFiles(string root, string pattern)
        {
            return Directory.GetFiles(root, pattern, SearchOption.AllDirectories)
                .Select(path => path.Replace('\\', '/'));
        }

        private static bool IsEngineOrPlugin(string path)
        {
            string project = Path.GetFullPath(".") + Path.DirectorySeparatorChar;
            string file = Path.GetFileName(path);
            return file.StartsWith("UnityEngine", StringComparison.Ordinal)
                || file.StartsWith("UnityEditor", StringComparison.Ordinal)
                || Path.GetFullPath(path).StartsWith(project, StringComparison.OrdinalIgnoreCase);
        }

        private static IEnumerable<Type> Flatten(Type type)
        {
            if (type.HasElementType)
            {
                return Flatten(type.GetElementType());
            }
            return type.IsGenericType ? type.GetGenericArguments().SelectMany(Flatten).Append(type) : new[] { type };
        }

        private static System.Reflection.Assembly Load(string name)
        {
            return AppDomain.CurrentDomain.GetAssemblies().Single(assembly => assembly.GetName().Name == name);
        }

        private static void AssertResolvableGuid(string path, string reference)
        {
            Assert.That(reference, Does.StartWith("GUID:"), path);
            Assert.That(AssetDatabase.GUIDToAssetPath(reference.Substring("GUID:".Length)),
                Does.EndWith(".asmdef"), $"{path}: {reference}");
        }
    }
}
