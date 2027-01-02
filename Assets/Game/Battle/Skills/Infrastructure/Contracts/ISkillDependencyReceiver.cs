using Tatica.Battle.Skills.Application.Contracts;
using Tatica.Shared.Infrastructure;

namespace Tatica.Battle.Skills.Infrastructure.Contracts
{
    /// <summary>유닛을 스폰하는 쪽이 스킬 실행에 필요한 전장의 타이머와 스킬 생성 창구를 전달하는 곳.</summary>
    public interface ISkillDependencyReceiver
    {
        /// <summary>스폰할 때마다 Unit.SetSpawn보다 먼저 호출한다.</summary>
        void SetDependencies(TimerScheduler timerScheduler, ISkillFactory skillFactory);
    }
}
