using System;

namespace Common.Scripts.Rxs
{
    /// <summary>값을 읽고 변화를 구독하는 창구. 값은 소유자만 바꾼다.</summary>
    public interface IReadOnlyRxValue<T>
    {
        event Action<T> OnChange;

        T Value { get; }
    }
}
