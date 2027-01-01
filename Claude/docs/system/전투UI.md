# 전장 화면

화면은 표시할 값의 소유 기능에 둔다. 여러 화면이 공유하는 표시 순서와 취소는 [BattleUiQueue](../../../Assets/Game/Battle/Hud/Presentation/Contracts/BattleUiQueue.cs)가 맡는다. 아래 경로는 `Assets/Game/Battle/` 기준이다.

| 변경할 동작 | 시작할 파일 | 경로 |
|---|---|---|
| 페이즈 배너, 회차, 남은 패배 횟수 | RoundPhaseView, RoundCounterView, RoundFailCountView | [Rounds/Presentation](../../../Assets/Game/Battle/Rounds/Presentation) |
| 남은 침략자 수 | RemainingInvaderCountView | [Waves/Presentation](../../../Assets/Game/Battle/Waves/Presentation) |
| 승패 창과 퇴장, 정산 값 표시 | BattleVictoryView, BattleDefeatView, ClearAndExitView, BattleSettlementAssembler | [Settlement/Presentation](../../../Assets/Game/Battle/Settlement/Presentation) |
| 진영 전환과 화면 비율 | BattlePerspectiveView, BattleCameraController, LetterboxCameraController | [CameraControl/Presentation](../../../Assets/Game/Battle/CameraControl/Presentation) |
| 소환 카드, 마나와 확률 | SummonTerminalView, SummonOfferView, StarRatesPanel | [SummonTerminal/Presentation](../../../Assets/Game/Battle/SummonTerminal/Presentation) |
| 개별 유닛의 능력치 | StatInfoPanel, StatCell | [Units/Presentation/Stats](../../../Assets/Game/Battle/Units/Presentation/Stats) |
| 시너지 목록과 상세 패널 | SynergyListPanel, SynergyDetailPanel | [Synergies/Presentation](../../../Assets/Game/Battle/Synergies/Presentation) |

## 시너지 상세 화면

[UXML](../../../Assets/Game/Battle/Synergies/Presentation/SynergyDetailPanel.uxml)과 [USS](../../../Assets/Game/Battle/Synergies/Presentation/SynergyDetailPanel.uss)는 패널 코드 옆에 있다. `UIDocument`가 생성한 트리에서 표시 대상을 찾는다. 패널을 연 채로 다른 시너지를 선택하면 효과와 구성원 두 섹션을 새 대상으로 바꾼다. 닫거나 비활성화할 때는 두 섹션의 구독을 모두 정리한다.

- `SynergyDetailEffectSection`은 단계 노드 사이에 연결선을 넣는다. 단계를 조회할 때 `progress-node`와 `progress-connector`를 구분한다.
- `SynergyDetailMemberList`는 구성원별 `unit` 요소에 전장 배치 여부를 표시한다. `unit--placed`와 `unit--bench` 클래스의 변경을 확인한다.

카드 바깥의 투명한 영역은 전장과 인디케이터 입력을 통과시킨다. 같은 인디케이터를 다시 클릭하거나 닫기 버튼 또는 바깥을 클릭하면 닫힌다. 드래그로는 닫지 않는다. 단계가 같아도 배치된 종류 수가 달라질 수 있어 시너지 재계산 뒤 숫자를 갱신한다.

## 전장 종료와 재시작

승패 창은 라운드가 확정해 보관하는 결과를 읽는다. 화면이 꺼진 동안 승패가 결정돼도 다시 켜면 결과를 표시할 수 있다. 전환 중 HUD를 닫으면 진행 중인 연출과 뒤에 예약한 표시를 함께 정리한다. 씬 재시작 때 카메라와 트랜스폼을 대상으로 한 트윈도 이전 객체와 함께 종료한다.

[시너지](시너지.md) · [소환 터미널](소환터미널.md) · [라운드](라운드와페이즈.md) · [전장 수명](../refactoring/battle-lifetime.md)
