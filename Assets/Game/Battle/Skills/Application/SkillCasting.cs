using System;
using Tatica.Battle.Skills.Application.Contracts;

namespace Tatica.Battle.Skills.Application
{
    /// <summary>
    /// 시전 시작 → 발사 → 연출 순서를 진행하고 마지막 시전의 끝만 시전자에게 알린다.
    /// 다운, 반환이나 전투 종료로 포기한 시전은 나중에 끝나도 알리지 않는다.
    /// </summary>
    public sealed class SkillCasting : ISkillCasting
    {
        private readonly ISkill _skill;
        private readonly ISkillPresentation _presentation;
        private readonly ISkillHost _host;

        private object _pendingCast; // 끝을 기다리는 시전. 시전마다 새 객체를 써서 서로 구분한다.

        public SkillCasting(ISkill skill, ISkillPresentation presentation, ISkillHost host)
        {
            _skill = skill ?? throw new ArgumentNullException(nameof(skill));
            _presentation = presentation ?? throw new ArgumentNullException(nameof(presentation));
            _host = host ?? throw new ArgumentNullException(nameof(host));
        }

        public bool CanCast => _skill.CanCast(_host);

        public void Cast()
        {
            var cast = new object();
            _pendingCast = cast;
            _host.HandleCastStarted();
            try
            {
                _host.Launch(_skill.CreateShot(), () => End(cast));
            }
            catch
            {
                // 발사에 실패하면 끝을 알릴 투사체가 없으므로 여기서 닫는다.
                End(cast);
                throw;
            }

            // 연출이 실패해도 이미 쏜 투사체가 끝을 알린다.
            _presentation.ShowCast();
        }

        public void Abandon()
        {
            _pendingCast = null;
        }

        private void End(object cast)
        {
            if (ReferenceEquals(_pendingCast, cast))
            {
                _pendingCast = null;
                _host.HandleCastEnded();
            }
        }
    }
}
