using System;

namespace Tatica.Battle.Rounds.Application.Contracts
{
    /// <summary>외부에서 읽고 변경을 구독할 수만 있는 라운드 값.</summary>
    public interface IRoundValue<T>
    {
        T Value { get; }

        /// <summary>값이 실제로 달라졌을 때 바뀐 값으로 알린다. 구독할 때 현재 값을 알리지는 않는다.</summary>
        event Action<T> OnChange;
    }
}
