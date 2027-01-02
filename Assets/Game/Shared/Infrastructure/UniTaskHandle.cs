using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;

namespace Tatica.Shared.Infrastructure
{
    public static class UniTaskHandleExtensions
    {
        public static UniTaskHandle ToHandle(this UniTask task)
            => new UniTaskHandle(task.AsTask());
    }

    /// <summary>기다리지 않고 시작한 UniTask가 끝났는지 여러 번 확인한다.</summary>
    public sealed class UniTaskHandle
    {
        private readonly Task _task;

        public UniTaskHandle(Task task) => _task = task ?? throw new ArgumentNullException(nameof(task));

        public bool IsCompleted => _task.IsCompleted;
    }
}
