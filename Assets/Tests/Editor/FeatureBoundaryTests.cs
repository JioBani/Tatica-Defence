using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Mono.Cecil;
using Mono.Cecil.Cil;
using NUnit.Framework;
using UnityEditor.Compilation;

namespace Tatica.Tests.Editor
{
    /// <summary>
    /// 같은 어셈블리를 쓰는 전장 기능끼리 공개 계약으로만 연결되는지 검사한다.
    /// internal은 기능 사이를 막지 못하므로 컴파일된 코드가 실제로 쓰는 타입을 읽는다.
    /// 인라인된 상수, 문자열과 리플렉션으로 찾는 타입은 잡지 못한다.
    /// </summary>
    public class FeatureBoundaryTests
    {
        private const string BattleRoot = "Tatica.Battle";
        private const string GameFlowRoot = "Tatica.GameFlow";
        private const string ComponentNamespace = "Tatica.Battle.Effects.Components";
        private const string ComponentAssembly = "Tatica.Battle.Abilities";
        private const string SampleRoot = "Tatica.Tests.Editor.BoundarySamples";
        private const string BattleAssembly = "Tatica.Battle.Unity";
        private const string GameFlowAssembly = "Tatica.GameFlow.Unity";
        private const string TestAssembly = "Tatica.Tests.Editor";

        private static readonly Dictionary<string, string> PureAssemblyLayers = new Dictionary<string, string>
        {
            ["Tatica.Battle.Values"] = "Domain.Contracts",
            ["Tatica.Battle.Contracts"] = "Application.Contracts",
            ["Tatica.Battle.Domain"] = "Domain",
            ["Tatica.Battle.Application"] = "Application",
        };

        private static readonly Dictionary<string, string> AbilityAssemblyLayers = new Dictionary<string, string>
        {
            [ComponentAssembly] = "Domain|Application",
            ["Tatica.Battle.Abilities.Unity"] = "Infrastructure|Presentation",
        };

        /// <summary>특성에 쓴 열거형 값을 읽으려면 그 열거형이 정의된 어셈블리도 찾아야 한다.</summary>
        private static DefaultAssemblyResolver _resolver;

        [OneTimeSetUp]
        public void CreateResolver()
        {
            _resolver = new DefaultAssemblyResolver();
            IEnumerable<string> folders = CompilationPipeline.GetAssemblies(AssembliesType.Editor)
                .Where(assembly => assembly.name == BattleAssembly || assembly.name == GameFlowAssembly || assembly.name == TestAssembly)
                .SelectMany(assembly => assembly.allReferences.Append(assembly.outputPath))
                .Select(Path.GetDirectoryName)
                .Distinct();
            foreach (string folder in folders)
            {
                _resolver.AddSearchDirectory(folder);
            }
        }

        [OneTimeTearDown]
        public void DisposeResolver()
        {
            _resolver.Dispose();
            _resolver = null;
        }

        [Test]
        public void SourceFiles_BattleFeatures_DeclareNamespaceOfTheirFolder()
        {
            string[] files = Directory.GetFiles("Assets/Game/Battle", "*.cs", SearchOption.AllDirectories);
            Assert.That(files, Is.Not.Empty);

            var violations = new List<string>();
            foreach (string path in files)
            {
                string folder = Path.GetDirectoryName(path).Replace('\\', '/');
                string expected = "Tatica." + folder.Substring("Assets/Game/".Length).Replace('/', '.');
                string[] actual = Regex.Matches(File.ReadAllText(path), @"^\s*namespace\s+([\w.]+)", RegexOptions.Multiline)
                    .Cast<Match>().Select(match => match.Groups[1].Value).ToArray();
                if (actual.Length != 1 || actual[0] != expected)
                {
                    violations.Add($"{path}: 예상 {expected}, 실제 {string.Join(", ", actual)}");
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [Test]
        public void CompiledTypes_PureAssemblies_BelongToFeatureLayer()
        {
            var violations = new List<string>();
            foreach (KeyValuePair<string, string> assembly in PureAssemblyLayers)
            {
                using (ModuleDefinition module = ReadModule(assembly.Key))
                {
                    var layer = new Regex($@"^{Regex.Escape(BattleRoot)}\.\w+\.{Regex.Escape(assembly.Value)}$");
                    violations.AddRange(module.Types
                        .Where(type => !IsCompilerType(type) && !layer.IsMatch(type.Namespace))
                        .Select(type => $"{assembly.Key}: {type.FullName}"));
                }
            }

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        /// <summary>전장 밖의 진행은 어느 전장 기능에도 속하지 않으므로 전장은 공개 계약으로만 쓴다.</summary>
        [Test]
        public void CompiledCode_GameFlow_UsesBattleOnlyThroughContracts()
        {
            using (ModuleDefinition module = ReadModule(GameFlowAssembly))
            {
                TypeDefinition[] types = module.Types
                    .Where(type => type.Namespace.StartsWith(GameFlowRoot + ".", StringComparison.Ordinal)).ToArray();

                Assert.That(types, Is.Not.Empty);
                Assert.That(types.SelectMany(type => FindViolations(type, BattleRoot)), Is.Empty);
            }
        }

        [Test]
        public void CompiledCode_BattleFeatures_UseOtherFeaturesOnlyThroughContracts()
        {
            var violations = new List<string>();
            var features = new HashSet<string>();
            foreach (string name in PureAssemblyLayers.Keys.Append(BattleAssembly))
            {
                using (ModuleDefinition module = ReadModule(name))
                {
                    foreach (TypeDefinition type in module.Types)
                    {
                        string feature = FindFeature(type.Namespace, BattleRoot);
                        if (feature != null)
                        {
                            features.Add(feature);
                            violations.AddRange(FindViolations(type, BattleRoot));
                        }
                    }
                }
            }

            Assert.That(features, Is.SupersetOf(new[] { "Rounds", "Units", "Combat", "Economy", "SummonTerminal" }), "검사한 기능");
            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        /// <summary>
        /// 스킬과 시너지마다 자기 정의·실행·연출만 알고, 정의는 실행과 계약을 모르는지 확인한다.
        /// 공용 구성 요소는 항목을 몰라야 하므로 어느 항목에도 속하지 않는 것으로 보고 같은 규칙을 적용한다.
        /// 여러 항목을 함께 아는 곳은 등록 목록을 가진 Tatica.Bootstrap뿐이므로 그 어셈블리는 검사하지 않는다.
        /// </summary>
        [Test]
        public void CompiledCode_Abilities_StayInOwnItemAndLayer()
        {
            var violations = new List<string>();
            var items = new HashSet<string>();
            foreach (KeyValuePair<string, string> assembly in AbilityAssemblyLayers)
            {
                var layer = new Regex($@"^\.({assembly.Value})$");
                using (ModuleDefinition module = ReadModule(assembly.Key))
                {
                    foreach (TypeDefinition type in module.Types.Where(type => !IsCompilerType(type)))
                    {
                        string item = FindAbility(type.Namespace);
                        bool isComponent = type.Namespace == ComponentNamespace && assembly.Key == ComponentAssembly;
                        bool isItem = item != null && layer.IsMatch(type.Namespace.Substring(item.Length));
                        if (!isComponent && !isItem)
                        {
                            violations.Add($"{assembly.Key}: {type.FullName}");
                            continue;
                        }

                        (string Member, TypeReference Type)[] uses = FindUsedTypes(type)
                            .SelectMany(use => Flatten(use.Type).Select(used => (use.Member, Type: FindOutermost(used))))
                            .ToArray();
                        violations.AddRange(uses
                            .Where(use => FindAbility(use.Type.Namespace) is string target && target != item)
                            .Select(use => $"{use.Member} → {use.Type.FullName}"));
                        if (isComponent)
                        {
                            violations.AddRange(FindViolations(type, BattleRoot));
                        }
                        else
                        {
                            items.Add(item);
                        }
                        if (type.Namespace.EndsWith(".Domain", StringComparison.Ordinal))
                        {
                            violations.AddRange(uses
                                .Where(use => Regex.IsMatch(use.Type.Namespace, @"^Tatica\..*\.Application(\.|$)"))
                                .Select(use => $"{use.Member} → {use.Type.FullName}"));
                        }
                    }
                }
            }

            Assert.That(items, Is.SupersetOf(new[]
            {
                "Tatica.Skills.FireArrow", "Tatica.Synergies.Bruiser", "Tatica.Summoners.Demacia.Synergy",
            }), "검사한 항목");
            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        [TestCase("Tatica.Skills.FireArrow.Domain", "Tatica.Skills.FireArrow")]
        [TestCase("Tatica.Synergies.Bruiser.Application", "Tatica.Synergies.Bruiser")]
        [TestCase("Tatica.Summoners.Noxus.Synergy.Presentation", "Tatica.Summoners.Noxus.Synergy")]
        [TestCase("Tatica.Battle.Effects.Components", null)]
        [TestCase("Tatica.Battle.Synergies.Application", null)]
        public void FindAbility_Namespace_ReturnsOwnerItem(string typeNamespace, string expected)
        {
            Assert.That(FindAbility(typeNamespace), Is.EqualTo(expected));
        }

        /// <summary>전용 구현을 가진 항목의 네임스페이스. 항목에 속하지 않으면 null이다.</summary>
        private static string FindAbility(string typeNamespace)
        {
            Match item = Regex.Match(typeNamespace, @"^Tatica\.(?:(?:Skills|Synergies)\.\w+|Summoners\.\w+\.Synergy)(?=\.|$)");
            return item.Success ? item.Value : null;
        }

        /// <summary>참조 방식마다 위반 시료를 두어 검사기가 실제로 찾아내는지 확인한다.</summary>
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesBase))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesInterface))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesField))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesProperty))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesEvent))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesParameter))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesGenericArgument))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesConstraint<BoundarySamples.First.Domain.InternalState>))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesAttribute))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesAttributeArgument))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesStaticCall))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesCreation))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesTypeOf))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesCatch))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesLambda))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesNestedType))]
        public void FindViolations_InternalTypeOfOtherFeature_ReportsIt(string sample)
        {
            string[] violations = FindSampleViolations(sample);

            Assert.That(violations, Is.Not.Empty);
            Assert.That(violations, Has.All.Contains(SampleRoot + ".First.Domain"));
        }

        [TestCase(nameof(BoundarySamples.Second.Domain.UsesContract))]
        [TestCase(nameof(BoundarySamples.Second.Domain.UsesOwnFeature))]
        public void FindViolations_ContractOrOwnType_ReportsNothing(string sample)
        {
            Assert.That(FindSampleViolations(sample), Is.Empty);
        }

        private static string[] FindSampleViolations(string sample)
        {
            using (ModuleDefinition module = ReadModule(TestAssembly))
            {
                TypeDefinition type = module.Types.Single(candidate =>
                    candidate.Namespace == SampleRoot + ".Second.Domain" && candidate.Name.Split('`')[0] == sample);
                return FindViolations(type, SampleRoot).ToArray();
            }
        }

        private static IEnumerable<string> FindViolations(TypeDefinition owner, string root)
        {
            string feature = FindFeature(owner.Namespace, root);
            return FindUsedTypes(owner)
                .SelectMany(use => Flatten(use.Type).Select(type => (use.Member, Type: FindOutermost(type))))
                .Where(use =>
                {
                    string target = FindFeature(use.Type.Namespace, root);
                    return target != null && target != feature
                        && !use.Type.Namespace.EndsWith(".Contracts", StringComparison.Ordinal);
                })
                .Select(use => $"{use.Member} → {use.Type.FullName}")
                .Distinct();
        }

        private static string FindFeature(string typeNamespace, string root)
        {
            return typeNamespace.StartsWith(root + ".", StringComparison.Ordinal)
                ? typeNamespace.Substring(root.Length + 1).Split('.')[0]
                : null;
        }

        /// <summary>선언, 특성과 본문에 나오는 타입을 모은다. 람다와 반복기는 중첩 타입으로 컴파일되므로 함께 읽는다.</summary>
        private static IEnumerable<(string Member, TypeReference Type)> FindUsedTypes(TypeDefinition type)
        {
            IEnumerable<TypeReference> declared = type.Interfaces.Select(contract => contract.InterfaceType)
                .Append(type.BaseType)
                .Concat(FindConstraints(type))
                .Concat(FindAttributes(type));
            foreach (TypeReference used in declared)
            {
                yield return (type.FullName, used);
            }

            foreach (FieldDefinition field in type.Fields)
            {
                foreach (TypeReference used in FindAttributes(field).Append(field.FieldType))
                {
                    yield return (field.FullName, used);
                }
            }

            // 속성과 이벤트의 타입은 접근자 메서드의 서명에 나온다.
            foreach (ICustomAttributeProvider member in type.Properties.Cast<ICustomAttributeProvider>().Concat(type.Events))
            {
                foreach (TypeReference used in FindAttributes(member))
                {
                    yield return (((MemberReference)member).FullName, used);
                }
            }

            foreach (MethodDefinition method in type.Methods)
            {
                IEnumerable<TypeReference> signature = FindMethodTypes(method)
                    .Concat(method.Overrides.SelectMany(FindMethodTypes))
                    .Concat(FindConstraints(method))
                    .Concat(FindAttributes(method))
                    .Concat(FindAttributes(method.MethodReturnType))
                    .Concat(method.Parameters.SelectMany(FindAttributes));
                IEnumerable<TypeReference> body = method.HasBody ? FindBodyTypes(method.Body) : new TypeReference[0];
                foreach (TypeReference used in signature.Concat(body))
                {
                    yield return (method.FullName, used);
                }
            }

            foreach ((string Member, TypeReference Type) used in type.NestedTypes.SelectMany(FindUsedTypes))
            {
                yield return used;
            }
        }

        private static IEnumerable<TypeReference> FindBodyTypes(MethodBody body)
        {
            IEnumerable<TypeReference> operands = body.Instructions.SelectMany(instruction =>
            {
                switch (instruction.Operand)
                {
                    case TypeReference type:
                        return new[] { type };
                    case FieldReference field:
                        return new[] { field.DeclaringType, field.FieldType };
                    case MethodReference method:
                        return FindMethodTypes(method);
                    case CallSite site:
                        return site.Parameters.Select(parameter => parameter.ParameterType).Append(site.ReturnType);
                    default:
                        return Enumerable.Empty<TypeReference>();
                }
            });
            return operands
                .Concat(body.Variables.Select(variable => variable.VariableType))
                .Concat(body.ExceptionHandlers.Select(handler => handler.CatchType));
        }

        private static IEnumerable<TypeReference> FindMethodTypes(MethodReference method)
        {
            IEnumerable<TypeReference> types = method.Parameters.Select(parameter => parameter.ParameterType)
                .Append(method.ReturnType)
                .Append(method.DeclaringType);
            return method is GenericInstanceMethod generic ? types.Concat(generic.GenericArguments) : types;
        }

        private static IEnumerable<TypeReference> FindConstraints(IGenericParameterProvider provider)
        {
            return provider.GenericParameters
                .SelectMany(parameter => parameter.Constraints)
                .Select(constraint => constraint.ConstraintType);
        }

        private static IEnumerable<TypeReference> FindAttributes(ICustomAttributeProvider provider)
        {
            return provider.CustomAttributes.SelectMany(attribute => attribute.ConstructorArguments
                .Concat(attribute.Properties.Select(property => property.Argument))
                .Concat(attribute.Fields.Select(field => field.Argument))
                .SelectMany(FindArgumentTypes)
                .Append(attribute.AttributeType));
        }

        private static IEnumerable<TypeReference> FindArgumentTypes(CustomAttributeArgument argument)
        {
            IEnumerable<TypeReference> values;
            switch (argument.Value)
            {
                case TypeReference type:
                    values = new[] { type };
                    break;
                case CustomAttributeArgument boxed:
                    values = FindArgumentTypes(boxed);
                    break;
                case CustomAttributeArgument[] items:
                    values = items.SelectMany(FindArgumentTypes);
                    break;
                default:
                    values = Enumerable.Empty<TypeReference>();
                    break;
            }
            return values.Append(argument.Type);
        }

        /// <summary>배열, 참조와 제네릭 안의 타입까지 펼친다.</summary>
        private static IEnumerable<TypeReference> Flatten(TypeReference type)
        {
            switch (type)
            {
                case null:
                case GenericParameter _:
                    return Enumerable.Empty<TypeReference>();
                case GenericInstanceType generic:
                    return generic.GenericArguments.SelectMany(Flatten).Append(generic.ElementType);
                case IModifierType modifier:
                    return Flatten(modifier.ElementType).Concat(Flatten(modifier.ModifierType));
                case TypeSpecification specification:
                    return Flatten(specification.ElementType);
                default:
                    return new[] { type };
            }
        }

        /// <summary>중첩 타입은 네임스페이스가 비어 있어 바깥 타입으로 소속을 정한다.</summary>
        private static TypeReference FindOutermost(TypeReference type)
        {
            while (type.DeclaringType != null)
            {
                type = type.DeclaringType;
            }
            return type;
        }

        private static bool IsCompilerType(TypeDefinition type)
        {
            // 컴파일러와 Unity가 어셈블리마다 넣는 타입이다.
            return type.Name.StartsWith("<", StringComparison.Ordinal)
                || type.Name.StartsWith("UnitySourceGenerated", StringComparison.Ordinal)
                || type.Namespace == "Microsoft.CodeAnalysis"
                || type.Namespace == "System.Runtime.CompilerServices";
        }

        private static ModuleDefinition ReadModule(string assemblyName)
        {
            string path = CompilationPipeline.GetAssemblies(AssembliesType.Editor)
                .Single(assembly => assembly.name == assemblyName).outputPath;
            return ModuleDefinition.ReadModule(path, new ReaderParameters { InMemory = true, AssemblyResolver = _resolver });
        }
    }
}
