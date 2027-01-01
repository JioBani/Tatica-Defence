using System;
using Common.Data.Skills.SkillDefinitions;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Battle.Skills.Infrastructure.Contracts;
using Tatica.Skills.FireArrow.Infrastructure;
using UnityEngine;

namespace Tatica.Battle.Bootstrap
{
    /// <summary>
    /// SkillAsset 타입에 따라 올바른 SkillCast 인스턴스를 생성한다.
    /// 새 스킬 추가 시 switch 분기를 추가한다.
    /// </summary>
    public class SkillFactory : MonoBehaviour, ISkillFactory
    {
        public SkillCast CreateSkill(SkillAsset data, AttackSource attacker)
        {
            return data switch
            {
                FireArrowAsset => new FireArrowCast(data, attacker),
                _ => throw new ArgumentException($"지원하지 않는 SkillAsset 타입: {data.GetType().Name}")
            };
        }
    }
}
