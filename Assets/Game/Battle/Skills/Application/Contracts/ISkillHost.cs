using System;
using Tatica.Battle.Combat.Application.Contracts;

namespace Tatica.Battle.Skills.Application.Contracts
{
    /// <summary>시전 절차가 씬의 시전자에게 요청하는 일.</summary>
    public interface ISkillHost : ISkillCasterState, ISkillMessageView
    {
        /// <summary>현재 대상에게 쏜다. 발사하지 못하면 예외를 던진다.</summary>
        /// <param name="onEnded">쏜 공격이 적중하거나 취소되어 끝나면 한 번 불린다.</param>
        void Launch(ShotRequest request, Action onEnded);

        /// <summary>시전을 시작했다. 쏜 공격이 끝날 때까지 대기 시간을 멈춰 둔다.</summary>
        void HandleCastStarted();

        /// <summary>시전한 공격이 끝났다. 포기한 시전은 알리지 않는다.</summary>
        void HandleCastEnded();
    }
}
