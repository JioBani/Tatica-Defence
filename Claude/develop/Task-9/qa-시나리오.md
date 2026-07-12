# QA 시나리오 — Task-9 엑스트라 라운드 클리어 확정 후 퇴장 조작

> 재실행 가능한 라이브 검증 절차. Battle 씬 Play 진입 전제.
> DoD(Req-163/167): ①정규 숨김·엑스트라 진입 시 '클리어 확정 후 퇴장' 버튼 노출 / ②클릭 시 확인 다이얼로그(확인/취소) / ③확인 시 승리(클리어 확정)·전장 종료 전이 + 버튼 숨김·연타 거부 / ④취소 시 무전이 / ⑤정규 라운드·패배 규칙 회귀 없음.

## 환경 / 제약

- 변경 지점: `RoundManager`(신규 `IsExtraRoundActive` RxValue<bool>·`ConfirmExtraClearAndExit` 게이팅 인텐트) + 신규 `ClearAndExitUiManager`(버튼/다이얼로그 얇은 UI).
- **UI 매니저 씬 배선 확인됨**: 씬에 인스턴스 1개, `exitButtonRoot=ClearExitButton`·`confirmDialogPanel=ClearExitConfirmPanel` 연결됨(인스펙터 작업 완료) → UI 레벨 콜백까지 라이브 검증 가능.
- `IsExtraRoundActive` 는 `IncrementRoundIndex` 에서 `CurrentExtraOrdinal>=0` 로 세팅, BattleWin/Lose 진입 시 false. `ConfirmExtraClearAndExit` 는 `inExtra && !alreadyEnded` 만 BattleWin 전이, 아니면 `Debug.LogError`(fail-loud·무전이).
- **동기 전이**: `ConfirmExtraClearAndExit → RequestStateChange(BattleWin)` 동기 → 단일 execute_code 호출에서 UI 콜백 구동 후 즉시 관측(async·SO 주입 불필요, 판별 술어=RoundIndex).
- 조작: `RoundIndex` 백킹필드·`_currentState`(베이스 private, notify 없이 세팅)·`IsExtraRoundActive.Value`. try/finally 원복. 런타임 상태라 Play 종료로도 리셋.

## 스텝

### S-1. DoD① 버튼 노출/숨김 (RoundManager 진입 감지 + UI 바인딩)
- 정규 증가(`IncrementRoundIndex` 0→1): `IsExtraRoundActive==false`, `exitButtonRoot.activeSelf==false`.
- 엑스트라 진입(`IncrementRoundIndex` normalCount-1→normalCount): `IsExtraRoundActive==true`, `exitButtonRoot.activeSelf==true`(UI OnChange 반응).
- 관측값 false: `exitButtonRoot.activeSelf==false`.

### S-2. DoD②③④ + 연타/가드 (UI 매니저 실제 콜백 + OnBattleWin 캡처)
엑스트라 상태(`_currentState=Combat`, RoundIndex=normalCount, IsExtraRoundActive=true)에서:
- ② `ui.OnClickClearAndExit()` → `confirmDialogPanel.activeSelf==true`.
- ④ `ui.OnClickCancelExit()` → dialog 닫힘 + CurrentState Combat 불변 + IsExtraRoundActive 유지 + OnBattleWin 0.
- ③ `ui.OnClickClearAndExit()`→`ui.OnClickConfirmExit()` → dialog 닫힘 + `CurrentState==BattleWin` + OnBattleWin 발행 1 + `IsExtraRoundActive==false` + `exitButtonRoot.activeSelf==false`(버튼 숨김).
- ③ 연타: 종료 후 `OnClickConfirmExit()`·`ConfirmExtraClearAndExit()` 재호출 → OnBattleWin 증가 없음(중복 승리 차단) + BattleWin 유지 + `Debug.LogError`.
- 가드/⑤: 정규(RoundIndex=0, 비-엑스트라)에서 `ConfirmExtraClearAndExit()` → CurrentState 불변(BattleWin 아님) + OnBattleWin 0 + `Debug.LogError`(정규 오종료 차단).

### S-3. fail-loud 로그 확인 (read_console)
`부적합 상태에서 호출` LogError 3건(연타 2·비-엑스트라 1) 실재 확인 — 조용한 실패 아님.

## 판정 매핑

| DoD | 방법 | 결과(2026-07-12) |
|-----|------|------|
| ① 정규 숨김·엑스트라 진입 버튼 노출 | S-1 | PASS |
| ② 클릭→확인 다이얼로그 | S-2 ② | PASS |
| ③ 확인→승리 종료·버튼 숨김·연타 거부 | S-2 ③+연타 + S-3 | PASS |
| ④ 취소 무전이 | S-2 ④ | PASS |
| ⑤ 정규/패배 규칙 회귀 없음 | S-1(정규 IsExtraRoundActive false)+가드(정규 오종료 차단). OnRoundLose·RemainingFailCount 경로는 본 패치 미변경(코드 확인, Task-8 검증분 유지) | PASS |

## 정리
- Play 종료(is_playing=false). OnBattleWin 구독 해제, 다이얼로그 닫음, `_currentState`·`RoundIndex`·`IsExtraRoundActive` 원복.

## 관측면 한계 / 보완
- 실제 버튼 픽셀 클릭/애니메이션이 아니라 UI 매니저 public 콜백(onClick 대상)을 직접 호출해 검증 — onClick 배선 자체(버튼→콜백)는 인스펙터 연결이며 컴포넌트 참조(exitButtonRoot/confirmDialogPanel)와 콜백 동작을 확인. 실제 onClick 연결은 스크린샷/수동 확인 영역.
- "승리 종료" 후 실제 정산(보상 배수·화면)은 SubFeature-28 범위 → 승리 종료 상태(BattleWin) 전이 + 정산 신호(OnBattleWinEventDto) 발행까지 확인.
