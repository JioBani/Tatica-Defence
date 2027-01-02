using System.Text.RegularExpressions;
using NUnit.Framework;
using Tatica.QA.Editor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tatica.Tests.Editor.QA
{
    /// <summary>QA 명세와 구현을 리플렉션으로 잇는 경로가 어셈블리와 함께 끊기지 않았는지 확인한다.</summary>
    public class QaSpecTests
    {
        [Test]
        public void Validate_CurrentSpec_MatchesEveryImplementedCommand()
        {
            // 어긋남이 있으면 검증기가 오류를 남기고, 예상하지 않은 오류 로그는 시험을 실패시킨다.
            LogAssert.Expect(LogType.Log, new Regex(@"^\[QA\] spec ↔ QaApi 정합 OK \(구현 슬라이스 메서드 [1-9]\d*개 검증\)"));

            QaSpecValidator.Validate(verbose: true);
        }
    }
}
