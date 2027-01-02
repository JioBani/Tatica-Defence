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
        private const string Bootstrap = "Tatica.Bootstrap";

        private static readonly string[] PureAssemblies = { Values, Contracts, Domain, Application, Content, Shared, Abilities };

        private static readonly string[] EngineAssemblies = { ContentUnity, SharedUnity, AbilitiesUnity, Bootstrap };

        // 기존 코드가 Assembly-CSharp에 남아 있는 동안만 허용한다. Domain과 항목별 전용 구현은 예외에 넣지 않는다.
        private static readonly string[] AutoReferencedAssemblies =
        {
            Values, Contracts, Application, Content, ContentUnity, Shared, SharedUnity, Bootstrap,
        };

        // 연결하는 유닛·공격·능력치 타입이 이관될 때까지 기본 어셈블리에 둔다. 새 파일이 함께 허용되지 않도록 파일마다 적는다.
        private static readonly string[] DefaultAssemblyFiles =
        {
            "Assets/Game/Battle/CameraControl/Presentation/AspectRatioPolicy.cs",
            "Assets/Game/Battle/CameraControl/Presentation/BattleCameraController.cs",
            "Assets/Game/Battle/CameraControl/Presentation/BattlePerspectiveView.cs",
            "Assets/Game/Battle/CameraControl/Presentation/LetterboxCameraController.cs",
            "Assets/Game/Battle/CameraControl/Presentation/LetterboxViewport.cs",
            "Assets/Game/Battle/Combat/Infrastructure/Attacker.cs",
            "Assets/Game/Battle/Combat/Infrastructure/AttackStrike.cs",
            "Assets/Game/Battle/Combat/Infrastructure/DamageInputReader.cs",
            "Assets/Game/Battle/Combat/Infrastructure/IShotExecution.cs",
            "Assets/Game/Battle/Combat/Infrastructure/Projectile.cs",
            "Assets/Game/Battle/Combat/Infrastructure/ProjectileGenerator.cs",
            "Assets/Game/Battle/Combat/Infrastructure/Victim.cs",
            "Assets/Game/Battle/Combat/Infrastructure/Contracts/AttackContext.cs",
            "Assets/Game/Battle/Combat/Infrastructure/Contracts/AttackSource.cs",
            "Assets/Game/Battle/Combat/Infrastructure/Contracts/AttackTarget.cs",
            "Assets/Game/Battle/Deployment/Infrastructure/RosterDeployedUnits.cs",
            "Assets/Game/Battle/Deployment/Infrastructure/Contracts/DeploymentCoordinator.cs",
            "Assets/Game/Battle/Deployment/Infrastructure/Contracts/SummonedUnitPlacementChanged.cs",
            "Assets/Game/Battle/Economy/Infrastructure/Contracts/EconomyProvider.cs",
            "Assets/Game/Battle/Effects/Infrastructure/ActionStateHookBinder.cs",
            "Assets/Game/Battle/Effects/Infrastructure/AttackHitHookBinder.cs",
            "Assets/Game/Battle/Effects/Infrastructure/EffectHookBinder.cs",
            "Assets/Game/Battle/Effects/Infrastructure/EffectReactionProvider.cs",
            "Assets/Game/Battle/Effects/Infrastructure/OnActionStateChangedHookProvider.cs",
            "Assets/Game/Battle/Effects/Infrastructure/OnAttackHitHookProvider.cs",
            "Assets/Game/Battle/Effects/Infrastructure/TimedStatModifier.cs",
            "Assets/Game/Battle/Effects/Infrastructure/UnitEffectTarget.cs",
            "Assets/Game/Battle/Effects/Infrastructure/Contracts/IEffectReactionSource.cs",
            "Assets/Game/Battle/Effects/Infrastructure/Contracts/IStatusEffectHook.cs",
            "Assets/Game/Battle/Effects/Infrastructure/Contracts/IStatusEffectHookProvider.cs",
            "Assets/Game/Battle/Effects/Infrastructure/Contracts/StatusEffect.cs",
            "Assets/Game/Battle/Effects/Infrastructure/Contracts/StatusEffectContext.cs",
            "Assets/Game/Battle/Effects/Infrastructure/Contracts/StatusEffectController.cs",
            "Assets/Game/Battle/Effects/Infrastructure/Contracts/StatusEffectHookProvider.cs",
            "Assets/Game/Battle/Effects/Infrastructure/Contracts/UnitEffectAction.cs",
            "Assets/Game/Battle/Fusion/Infrastructure/RosterFusionUnits.cs",
            "Assets/Game/Battle/Fusion/Infrastructure/Contracts/FusionCoordinator.cs",
            "Assets/Game/Battle/Fusion/Infrastructure/Contracts/SummonedUnitFused.cs",
            "Assets/Game/Battle/Rounds/Infrastructure/Contracts/BattleEntry.cs",
            "Assets/Game/Battle/Rounds/Infrastructure/Contracts/BattleLost.cs",
            "Assets/Game/Battle/Rounds/Infrastructure/Contracts/BattleWon.cs",
            "Assets/Game/Battle/Rounds/Infrastructure/Contracts/MissionCompleted.cs",
            "Assets/Game/Battle/Rounds/Infrastructure/Contracts/RoundCoordinator.cs",
            "Assets/Game/Battle/Rounds/Presentation/RoundCounterFormatter.cs",
            "Assets/Game/Battle/Rounds/Presentation/RoundCounterView.cs",
            "Assets/Game/Battle/Rounds/Presentation/RoundFailCountView.cs",
            "Assets/Game/Battle/Rounds/Presentation/RoundPhaseView.cs",
            "Assets/Game/Battle/Settlement/Presentation/BattleDefeatView.cs",
            "Assets/Game/Battle/Settlement/Presentation/BattleSettlementAssembler.cs",
            "Assets/Game/Battle/Settlement/Presentation/BattleSettlementResult.cs",
            "Assets/Game/Battle/Settlement/Presentation/BattleVictoryView.cs",
            "Assets/Game/Battle/Settlement/Presentation/ClearAndExitView.cs",
            "Assets/Game/Battle/Skills/Infrastructure/SkillCaster.cs",
            "Assets/Game/Battle/Skills/Infrastructure/Contracts/ISkillDependencyReceiver.cs",
            "Assets/Game/Battle/SummonTerminal/Infrastructure/RosterSummonedUnits.cs",
            "Assets/Game/Battle/SummonTerminal/Infrastructure/UnitySummonRandom.cs",
            "Assets/Game/Battle/SummonTerminal/Infrastructure/Contracts/SummonCoordinator.cs",
            "Assets/Game/Battle/SummonTerminal/Presentation/DeploymentLimitText.cs",
            "Assets/Game/Battle/SummonTerminal/Presentation/RefundDropZone.cs",
            "Assets/Game/Battle/SummonTerminal/Presentation/StarRatesPanel.cs",
            "Assets/Game/Battle/SummonTerminal/Presentation/SummonFailureMessage.cs",
            "Assets/Game/Battle/SummonTerminal/Presentation/SummonOfferView.cs",
            "Assets/Game/Battle/SummonTerminal/Presentation/SummonTerminalView.cs",
            "Assets/Game/Battle/Synergies/Infrastructure/SynergyBinder.cs",
            "Assets/Game/Battle/Synergies/Infrastructure/SynergyEffectHost.cs",
            "Assets/Game/Battle/Synergies/Infrastructure/Contracts/SynergiesRecalculated.cs",
            "Assets/Game/Battle/Synergies/Presentation/SynergyDetailEffectSection.cs",
            "Assets/Game/Battle/Synergies/Presentation/SynergyDetailMemberList.cs",
            "Assets/Game/Battle/Synergies/Presentation/SynergyDetailPanel.cs",
            "Assets/Game/Battle/Synergies/Presentation/SynergyIndicator.cs",
            "Assets/Game/Battle/Synergies/Presentation/SynergyIndicatorRatioCalculator.cs",
            "Assets/Game/Battle/Synergies/Presentation/SynergyInfoPanel.cs",
            "Assets/Game/Battle/Synergies/Presentation/SynergyListPanel.cs",
            "Assets/Game/Battle/Units/Infrastructure/Invader.cs",
            "Assets/Game/Battle/Units/Infrastructure/Mover.cs",
            "Assets/Game/Battle/Units/Infrastructure/Contracts/ActionStateController.cs",
            "Assets/Game/Battle/Units/Infrastructure/Contracts/InvaderDefeated.cs",
            "Assets/Game/Battle/Units/Infrastructure/Contracts/SpawnedUnits.cs",
            "Assets/Game/Battle/Units/Infrastructure/Contracts/SummonedUnit.cs",
            "Assets/Game/Battle/Units/Infrastructure/Contracts/SummonedUnitDragged.cs",
            "Assets/Game/Battle/Units/Infrastructure/Contracts/SummonedUnitRoster.cs",
            "Assets/Game/Battle/Units/Infrastructure/Contracts/SummonedUnitRosterChanged.cs",
            "Assets/Game/Battle/Units/Infrastructure/Contracts/Summoner.cs",
            "Assets/Game/Battle/Units/Infrastructure/Contracts/SummonerDowned.cs",
            "Assets/Game/Battle/Units/Infrastructure/Contracts/SummonerRoster.cs",
            "Assets/Game/Battle/Units/Infrastructure/Contracts/Unit.cs",
            "Assets/Game/Battle/Units/Infrastructure/Contracts/UnitGenerator.cs",
            "Assets/Game/Battle/Units/Presentation/HealthBar.cs",
            "Assets/Game/Battle/Units/Presentation/Animation/UnitAnimator.cs",
            "Assets/Game/Battle/Units/Presentation/Stats/StatCell.cs",
            "Assets/Game/Battle/Units/Presentation/Stats/StatInfoPanel.cs",
            "Assets/Game/Battle/Units/Presentation/Stats/UnitStatKindExtensions.cs",
            "Assets/Game/Battle/Waves/Infrastructure/WaveSpawner.cs",
            "Assets/Game/Battle/Waves/Infrastructure/WaveState.cs",
            "Assets/Game/Battle/Waves/Infrastructure/Contracts/WaveCleared.cs",
            "Assets/Game/Battle/Waves/Presentation/InvaderCell.cs",
            "Assets/Game/Battle/Waves/Presentation/InvaderGrid.cs",
            "Assets/Game/Battle/Waves/Presentation/InvaderPreview.cs",
            "Assets/Game/Battle/Waves/Presentation/NextWaveView.cs",
            "Assets/Game/Battle/Waves/Presentation/RemainingInvaderCountView.cs",
            "Assets/Game/GameFlow/Infrastructure/BattleExit.cs",
        };

        private static readonly string[] TestFrameworkAssemblies = { "UnityEngine.TestRunner", "UnityEditor.TestRunner" };

        // 엔진을 참조하는 어셈블리에는 Unity가 설정과 상관없이 붙인다. 실제로 쓰는지는 컴파일된 DLL에서 확인한다.
        private static readonly string[] ImplicitUnityAssemblies = { "UnityEngine.UI", "UnityEditor.UI" };

        // 플러그인 연동과 공용 입력 도구를 모은 Shared.Unity만 직접 지정한다. 다른 경계 어셈블리로 번지면 실패한다.
        private static readonly Dictionary<string, string[]> AllowedPackages = new Dictionary<string, string[]>
        {
            [SharedUnity] = new[] { "UniTask", "UnityEngine.UI" },
        };

        private static readonly Dictionary<string, string[]> AllowedPlugins = new Dictionary<string, string[]>
        {
            [DomainTests] = new[] { "nunit.framework.dll" },
            [SharedUnity] = new[] { "DOTween.dll" },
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
            [Bootstrap] = new[] { Abilities, AbilitiesUnity, Application, Contracts, Content },
        };

        [TestCase(AssembliesType.Editor)]
        [TestCase(AssembliesType.PlayerWithoutTestAssemblies)]
        public void SourceFiles_MigratedFolders_BelongToExpectedAssembly(AssembliesType type)
        {
            Dictionary<string, string> actualOwners = CompilationPipeline.GetAssemblies(type)
                .SelectMany(assembly => assembly.sourceFiles.Select(path => (path: path.Replace('\\', '/'), assembly.name)))
                .ToDictionary(source => source.path, source => source.name);
            string[] files = FindFiles("Assets/Game", "*.cs")
                .Concat(FindFiles("Assets/Tests/Editor", "*.cs").Where(path => FindExpectedOwner(path) != null))
                .ToArray();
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

                // 테스트 어셈블리는 플레이어에 들어가지 않아야 한다.
                if (expected == DomainTests && type != AssembliesType.Editor)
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
                .Select(source => $"{source.Key}: 이관 폴더 밖의 파일이 {source.Value}에 포함됨"));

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
                    IEnumerable<string> expected = allowed;
                    if (assembly.name == DomainTests)
                    {
                        expected = allowed.Concat(TestFrameworkAssemblies);
                    }
                    else if (EngineAssemblies.Contains(assembly.name))
                    {
                        expected = allowed.Concat(ImplicitUnityAssemblies).Concat(FindAllowed(AllowedPackages, assembly.name));
                    }
                    violations.AddRange(references.Except(expected)
                        .Select(reference => $"{assembly.name} → {reference}"));
                }
                else
                {
                    // 기본 어셈블리는 임시로 자동 참조를 연 대상만 볼 수 있다.
                    violations.AddRange(references.Where(AllowedReferences.ContainsKey)
                        .Except(AutoReferencedAssemblies)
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
            Assert.That(names.Contains(DomainTests), Is.EqualTo(type == AssembliesType.Editor));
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
            string[] unexpected = FindUsedAssemblies(name)
                .Except(AllowedReferences[name])
                .Except(FindAllowed(AllowedPackages, name))
                .Except(FindAllowed(AllowedPlugins, name).Select(Path.GetFileNameWithoutExtension))
                .Where(reference => reference != "UnityEngine"
                    && !(reference.StartsWith("UnityEngine.", StringComparison.Ordinal)
                        && reference.EndsWith("Module", StringComparison.Ordinal)))
                .ToArray();

            Assert.That(unexpected, Is.Empty);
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
                bool isTest = name == DomainTests;

                Assert.That((string)settings["name"], Is.EqualTo(name), path);
                Assert.That((bool)settings["noEngineReferences"], Is.EqualTo(!EngineAssemblies.Contains(name)), path + ": 엔진 참조");
                Assert.That((bool)settings["overrideReferences"], Is.True, path + ": 플러그인 직접 지정");
                Assert.That((bool)settings["autoReferenced"], Is.EqualTo(AutoReferencedAssemblies.Contains(name)), path + ": 자동 참조");
                Assert.That(settings["precompiledReferences"].Values<string>(),
                    Is.EqualTo(FindAllowed(AllowedPlugins, name)), path + ": 플러그인");
                Assert.That(settings["includePlatforms"].Values<string>(),
                    Is.EqualTo(isTest ? new[] { "Editor" } : new string[0]), path + ": 플랫폼");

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

        private static string FindExpectedOwner(string path)
        {
            if (Regex.IsMatch(path, "^Assets/Tests/Editor/Battle/[^/]+/Domain/"))
            {
                return DomainTests;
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

            // 배치 칸은 기존 보유 목록을 읽고 HUD는 기존 화면과 DOTween을 사용하므로 그 의존성이 정리될 때까지 기본 어셈블리에 둔다.
            if (path.StartsWith("Assets/Game/Battle/Deployment/Presentation/", StringComparison.Ordinal)
                || path.StartsWith("Assets/Game/Battle/Hud/Presentation/", StringComparison.Ordinal)
                || DefaultAssemblyFiles.Contains(path))
            {
                return "Assembly-CSharp";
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
