using System;
using System.Linq;
using NUnit.Framework;

namespace Tatica.Tests.Editor
{
    public class TypeNamingTests
    {
        private static readonly string[] ForbiddenSuffixes =
        {
            "Manager", "Service", "Helper", "Utils", "Data"
        };

        /// <summary>기존 Unity 어셈블리와 이관한 프로젝트 어셈블리에 같은 명명 규칙을 적용한다.</summary>
        [Test]
        public void ProjectTypes_CompiledAssemblies_HaveSpecificRoleNames()
        {
            var assemblies = AppDomain.CurrentDomain.GetAssemblies()
                .Where(assembly => !assembly.IsDynamic && IsProjectAssembly(assembly.GetName().Name))
                .ToArray();

            Assert.That(assemblies, Is.Not.Empty);
            var violations = assemblies
                .SelectMany(assembly => assembly.GetTypes())
                // Unity가 스크립트 목록을 기록할 때 생성하는 중첩 타입은 프로젝트 소스에 없다.
                .Where(type => type.DeclaringType?.Name.StartsWith(
                    "UnitySourceGeneratedAssemblyMonoScriptTypes_", StringComparison.Ordinal) != true)
                .Where(type => HasForbiddenSuffix(type.Name))
                .Select(type => type.FullName)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray();

            Assert.That(violations, Is.Empty, string.Join(Environment.NewLine, violations));
        }

        private static bool IsProjectAssembly(string name)
        {
            return name == "Assembly-CSharp" || name == "Assembly-CSharp-Editor"
                || name == "Tatica" || name.StartsWith("Tatica.", StringComparison.Ordinal);
        }

        private static bool HasForbiddenSuffix(string name)
        {
            // 제네릭 타입 이름 뒤에 붙는 형식 매개변수 개수를 제외한다.
            string typeName = name.Split('`')[0];
            return ForbiddenSuffixes.Any(suffix => typeName.EndsWith(suffix, StringComparison.Ordinal));
        }
    }
}
