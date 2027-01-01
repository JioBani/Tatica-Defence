# 상태 조회와 통지

공통 [StateBase 폴더](../../../../Assets/Common/Scripts/StateBase/)에는 상태를 관찰하고 애니메이션에 연결하는 코드가 있다. 상태의 원본과 전이 규칙은 [행동 상태](../행동상태.md)와 [라운드](../라운드와페이즈.md)가 각각 보유한다.

| 타입 | 용도 |
|---|---|
| [IStateSource<T>](../../../../Assets/Common/Scripts/StateBase/IStateSource.cs) | 현재 상태 조회와 리스너 등록·해제 |
| [IStateListener<T>](../../../../Assets/Common/Scripts/StateBase/IStateListener.cs) | 진입·실행·이탈 통지 수신 |
| [StateAnimator<T>](../../../../Assets/Common/Scripts/StateBase/StateAnimator.cs) | 상태 통지를 애니메이션과 연결 |

유닛 행동은 `UnitActionState`, 라운드는 `RoundPhase`를 사용한다. 구독 해제에는 등록한 객체와 같은 인스턴스를 사용한다. 상태 전환은 해당 기능의 공개 행동으로 요청한다.
