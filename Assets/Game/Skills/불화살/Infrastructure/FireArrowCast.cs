using Common.Data.Skills.SkillDefinitions;
using Common.Scripts.BubbleMessage;
using Tatica.Battle.Combat.Infrastructure.Contracts;
using Tatica.Battle.Skills.Application.Contracts;

namespace Tatica.Skills.FireArrow.Infrastructure
{
    /// <summary>현재 대상에게 불화살 한 발을 쏜다.</summary>
    public class FireArrowCast : SkillCast
    {
        /// <summary>스킬 정의 데이터 (계수 등 SO에서 읽어온 데이터)</summary>
        private readonly SkillAsset _data;
        private readonly AttackSource _attacker;

        public FireArrowCast(SkillAsset data, AttackSource attacker)
        {
            _data = data;
            _attacker = attacker;
        }

        public override bool CanCast()
        {
            return _attacker.Victim;
        }

        protected override SkillExecution CreateExecution()
        {
            return new FireArrowExecutor(_data, _attacker, _attacker.Victim);
        }

        protected override void Launch(SkillExecution execution)
        {
            BubbleMessageSpawner.Instance.SpawnAtWorld("불화살", _attacker.transform.position);
            _attacker.Launch(_attacker.Victim, execution);
        }
    }
}
