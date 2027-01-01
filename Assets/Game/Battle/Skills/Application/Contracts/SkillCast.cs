using System;

namespace Tatica.Battle.Skills.Application.Contracts
{
    /// <summary>스킬 시전. 시전할 때마다 실행 객체를 새로 만들어 연속으로 쏜 공격의 끝을 서로 구분한다.</summary>
    public abstract class SkillCast
    {
        /// <summary>시전을 시작했다. 발사하기 전에 알린다.</summary>
        public event Action<SkillExecution> OnCastEvent;

        /// <summary>시전한 공격이 적중하거나 취소되어 끝났다.</summary>
        public event Action<SkillExecution> OnEndEvent;

        public abstract bool CanCast();

        public void Cast()
        {
            SkillExecution execution = CreateExecution();
            execution.OnEndEvent += NotifyEnded;
            OnCastEvent?.Invoke(execution);
            try
            {
                Launch(execution);
            }
            catch
            {
                // 발사에 실패하면 끝을 알릴 투사체가 없으므로 여기서 닫는다.
                execution.Cancel();
                throw;
            }
        }

        protected abstract SkillExecution CreateExecution();

        /// <summary>실행을 투사체에 넘기는 일은 맨 마지막에 한다. 넘긴 뒤 예외가 나면 날아가는 공격이 취소된다.</summary>
        protected abstract void Launch(SkillExecution execution);

        private void NotifyEnded(SkillExecution execution)
        {
            OnEndEvent?.Invoke(execution);
        }
    }
}
