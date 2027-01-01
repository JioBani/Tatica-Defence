using System;

namespace Common.Scripts.StateBase
{
    /// <summary>현재 상태를 조회하고 상태 변화를 구독할 수 있는 컴포넌트. 상태를 바꾸는 권한은 제공하지 않는다.</summary>
    public interface IStateSource<T> where T : struct, Enum
    {
        T CurrentState { get; }

        /// <summary>리스너를 등록한다. 이미 등록된 리스너는 무시한다.</summary>
        void RegisterListener(IStateListener<T> listener);

        void UnregisterListener(IStateListener<T> listener);
    }
}
