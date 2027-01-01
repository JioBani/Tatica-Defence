using System;

namespace Common.Scripts.StateBase
{
    /// <summary>
    /// 상태의 진입·실행·종료 통지를 받는 인터페이스
    /// 하나의 클래스가 여러 종류의 상태를 구독할 수 있도록 상태 타입마다 구현한다.
    /// </summary>
    public interface IStateListener<T> where T : struct, Enum
    {
        /// <summary>
        /// 상태 진입 시 호출됩니다.
        /// </summary>
        void OnStateEnter(T stateType);

        /// <summary>
        /// 상태 실행 중 매 프레임 호출됩니다.
        /// </summary>
        void OnStateRun(T stateType);

        /// <summary>
        /// 상태 종료 시 호출됩니다.
        /// </summary>
        void OnStateExit(T stateType);
    }
}
