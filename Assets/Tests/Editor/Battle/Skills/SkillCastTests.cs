using System;
using System.Collections.Generic;
using NUnit.Framework;
using Tatica.Battle.Skills.Application.Contracts;

namespace Tatica.Tests.Editor.Battle.Skills
{
    /// <summary>겹쳐 시전한 공격이 각자의 실행으로 끝나고, 처리에 실패해도 끝을 알리는지 검사한다.</summary>
    public class SkillCastTests
    {
        [Test]
        public void Cast_Overlapping_ReportsExecutionThatEnded()
        {
            var skill = new QueuedSkillCast();
            var started = new List<SkillExecution>();
            var ended = new List<SkillExecution>();
            skill.OnCastEvent += started.Add;
            skill.OnEndEvent += ended.Add;

            skill.Cast();
            skill.Cast();
            Assert.That(started, Is.EqualTo(skill.Launched), "시전 통지와 발사는 같은 실행을 쓴다.");
            Assert.That(started[0], Is.Not.SameAs(started[1]));

            skill.Launched[0].Hit(true);
            skill.Launched[1].Cancel();

            Assert.That(ended, Is.EqualTo(skill.Launched));
        }

        [Test]
        public void Hit_ExecuteThrows_StillNotifiesEndOnce()
        {
            var skill = new QueuedSkillCast { ExecuteError = new InvalidOperationException("피해 처리 실패") };
            int endCount = 0;
            skill.OnEndEvent += _ => endCount++;
            skill.Cast();

            Assert.That(() => skill.Launched[0].Hit(true), Throws.InvalidOperationException);
            skill.Launched[0].Cancel();

            Assert.That(endCount, Is.EqualTo(1));
        }

        private sealed class QueuedSkillCast : SkillCast
        {
            public readonly List<SkillExecution> Launched = new List<SkillExecution>();

            public Exception ExecuteError;

            public override bool CanCast()
            {
                return true;
            }

            protected override SkillExecution CreateExecution()
            {
                return new Execution(ExecuteError);
            }

            protected override void Launch(SkillExecution execution)
            {
                Launched.Add(execution);
            }
        }

        private sealed class Execution : SkillExecution
        {
            private readonly Exception _error;

            public Execution(Exception error)
            {
                _error = error;
            }

            protected override void Execute(bool isAttackerPresent)
            {
                if (_error != null)
                {
                    throw _error;
                }
            }
        }
    }
}
