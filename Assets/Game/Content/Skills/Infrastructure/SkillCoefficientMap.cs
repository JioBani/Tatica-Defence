using System;
using Tatica.Shared.Infrastructure;

namespace Tatica.Content.Skills.Infrastructure
{
    /// <summary>계수 이름으로 입력값을 찾는 직렬화 목록.</summary>
    [Serializable]
    public class SkillCoefficientMap : SerializableDictionary<string, SkillCoefficientRecord>
    {
    }
}
