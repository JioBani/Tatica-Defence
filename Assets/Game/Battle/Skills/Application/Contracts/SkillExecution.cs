using System;
using Tatica.Battle.Combat.Application.Contracts;

namespace Tatica.Battle.Skills.Application.Contracts
{
    /// <summary>시전 한 번의 실행. 적중과 취소 중 먼저 온 쪽만 처리하고 끝을 한 번 알린다.</summary>
    public abstract class SkillExecution : IShotExecution
    {
        private bool _isClosed;

        public event Action<SkillExecution> OnEndEvent;

        public void Hit(bool isAttackerPresent)
        {
            if (TryClose())
            {
                try
                {
                    Execute(isAttackerPresent);
                }
                finally
                {
                    OnEndEvent?.Invoke(this);
                }
            }
        }

        public void Cancel()
        {
            if (TryClose())
            {
                OnEndEvent?.Invoke(this);
            }
        }

        /// <param name="isAttackerPresent">시전한 유닛이 아직 전장에 있으면 true. 아니면 그 유닛을 읽거나 알리지 않는다.</param>
        protected abstract void Execute(bool isAttackerPresent);

        private bool TryClose()
        {
            bool isFirst = !_isClosed;
            _isClosed = true;
            return isFirst;
        }
    }
}
