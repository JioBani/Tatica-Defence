using System;
using System.Collections.Generic;
using Tatica.Battle.Rounds.Application.Contracts;

namespace Tatica.Battle.Rounds.Application
{
    /// <summary>상태 소유자의 값을 그대로 읽는다. 값을 따로 저장하지 않는다.</summary>
    internal sealed class RoundValue<T> : IRoundValue<T>
    {
        private readonly Func<T> _read;

        public RoundValue(Func<T> read)
        {
            _read = read;
        }

        public event Action<T> OnChange;

        public T Value => _read();

        /// <summary>상태를 바꾸기 전의 값과 비교해 달라졌을 때만 알린다.</summary>
        public void NotifyIfChanged(T previous)
        {
            T current = Value;
            if (!EqualityComparer<T>.Default.Equals(previous, current))
            {
                OnChange?.Invoke(current);
            }
        }
    }
}
