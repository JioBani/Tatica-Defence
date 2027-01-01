using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tatica.Battle.Combat.Application.Contracts;
using Tatica.Battle.Combat.Domain.Contracts;
using Tatica.Battle.Skills.Application;
using Tatica.Battle.Skills.Application.Contracts;

namespace Tatica.Tests.Editor.Battle.Skills
{
    /// <summary>시전 순서와, 기다리는 시전의 끝만 한 번 알리는지 검사한다.</summary>
    public class SkillCastingTests
    {
        private RecordingHost _host;
        private SkillCasting _casting;

        [SetUp]
        public void SetUp()
        {
            _host = new RecordingHost();
            _casting = new SkillCasting(new PlainSkill(), new PlainPresentation(_host), _host);
        }

        [Test]
        public void CanCast_ReadsCasterState()
        {
            Assert.That(_casting.CanCast, Is.False);

            _host.HasTarget = true;

            Assert.That(_casting.CanCast, Is.True);
        }

        [Test]
        public void Cast_Succeeded_StartsThenLaunchesThenShows()
        {
            _casting.Cast();

            Assert.That(_host.Calls, Is.EqualTo(new[] { "시작", "발사", "연출" }));
        }

        [Test]
        public void ShotEnded_Twice_NotifiesOnce()
        {
            _casting.Cast();
            _host.Calls.Clear();

            _host.Shots[0]();
            _host.Shots[0]();

            Assert.That(_host.Calls, Is.EqualTo(new[] { "끝" }));
        }

        [Test]
        public void ShotEnded_NewerCastPending_NotifiesOnlyForNewer()
        {
            _casting.Cast();
            _casting.Cast();
            _host.Calls.Clear();

            _host.Shots[0]();
            Assert.That(_host.Calls, Is.Empty);

            _host.Shots[1]();
            Assert.That(_host.Calls, Is.EqualTo(new[] { "끝" }));
        }

        [Test]
        public void ShotEnded_Abandoned_DoesNotNotify()
        {
            _casting.Cast();
            _casting.Abandon();
            _host.Calls.Clear();

            _host.Shots[0]();

            Assert.That(_host.Calls, Is.Empty);
        }

        [Test]
        public void Cast_LaunchFails_NotifiesEndAndRethrows()
        {
            _host.LaunchError = new InvalidOperationException("발사 실패");

            Assert.That(() => _casting.Cast(), Throws.Exception.SameAs(_host.LaunchError));

            Assert.That(_host.Calls, Is.EqualTo(new[] { "시작", "끝" }));
        }

        [Test]
        public void Cast_PresentationFails_WaitsForLaunchedShot()
        {
            _host.MessageError = new InvalidOperationException("연출 실패");

            Assert.That(() => _casting.Cast(), Throws.Exception.SameAs(_host.MessageError));
            Assert.That(_host.Calls, Is.EqualTo(new[] { "시작", "발사" }));

            _host.Shots[0]();
            Assert.That(_host.Calls, Is.EqualTo(new[] { "시작", "발사", "끝" }));
        }

        private sealed class PlainSkill : ISkill
        {
            public bool CanCast(ISkillCasterState caster)
            {
                return caster.HasTarget;
            }

            public ShotRequest CreateShot()
            {
                return new ShotRequest(AttackCause.Skill, _ => 0f);
            }
        }

        private sealed class PlainPresentation : ISkillPresentation
        {
            private readonly ISkillMessageView _view;

            public PlainPresentation(ISkillMessageView view)
            {
                _view = view;
            }

            public void ShowCast()
            {
                _view.ShowMessage("연출");
            }
        }

        private sealed class RecordingHost : ISkillHost
        {
            public readonly List<string> Calls = new List<string>();
            public readonly List<Action> Shots = new List<Action>();

            public Exception LaunchError;
            public Exception MessageError;

            public bool HasTarget { get; set; }

            public void ShowMessage(string text)
            {
                if (MessageError != null)
                {
                    throw MessageError;
                }
                Calls.Add(text);
            }

            public void Launch(ShotRequest request, Action onEnded)
            {
                if (LaunchError != null)
                {
                    throw LaunchError;
                }
                Calls.Add("발사");
                Shots.Add(onEnded);
            }

            public void HandleCastStarted()
            {
                Calls.Add("시작");
            }

            public void HandleCastEnded()
            {
                Calls.Add("끝");
            }
        }
    }
}
