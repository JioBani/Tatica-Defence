# QA 실행 로그 — Task-9 엑스트라 라운드 클리어 확정 후 퇴장 조작

실행: 2026-07-12 / 대상: DoD①(정규 숨김·엑스트라 진입 버튼 노출) · ②(클릭→확인 다이얼로그) · ③(확인→승리 종료·버튼 숨김·연타 거부) · ④(취소 무전이) · ⑤(정규/패배 규칙 회귀 없음)
매체: Battle 씬 Play 진입, `execute_code` 로 실제 `RoundManager`·`ClearAndExitUiManager` 콜백 직접 구동 + `OnBattleWinEventDto` 구독 캡처 + `read_console` fail-loud 확인.

## 환경 / UI 배선 스냅샷
```
normalCount=5 IsExtraRoundActive(init)=False CurrentExtraOrdinal=-1
ClearAndExitUiManager 인스턴스 수=1
UI GO active=True | exitButtonRoot=ClearExitButton | confirmDialogPanel=ClearExitConfirmPanel
초기: exitButtonRoot.activeSelf=False confirmDialogPanel.activeSelf=False
```
- UI 매니저가 씬에 배선되고 컴포넌트 참조(버튼/다이얼로그 GO)가 연결됨 → UI 레벨 종단 검증 가능. 초기(정규) 버튼 숨김·다이얼로그 닫힘.

## S-1. DoD① 엑스트라 진입 관측 → 버튼 노출/숨김
```
[정규 증가 0→1] IsExtraRoundActive=False (exp false) | exitBtn.activeSelf=False (exp false)
[엑스트라 진입 4→5] IsExtraRoundActive=True (exp true) | exitBtn.activeSelf=True (exp true, UI 반응)
[관측값 false 로] exitBtn.activeSelf=False (exp false, UI 반응)
[restore] RoundIndex=1 IsExtraRoundActive=False exitBtn.activeSelf=False
```
- 판정: 정규 회차 증가 시 `IsExtraRoundActive` 안 켜짐·버튼 숨김. `IncrementRoundIndex` 가 엑스트라(normalCount) 진입 시 참으로 올리고, UI 매니저가 OnChange 구독으로 `exitButtonRoot` 를 노출. 관측값 내려가면 즉시 숨김. **DoD① PASS.**

## S-2. DoD②③④ + 연타/가드 (UI 콜백 실제 구동)
```
== DoD② 클릭→확인 다이얼로그 ==
  confirmDialogPanel.activeSelf=True (exp true)
== DoD④ 취소 무전이 ==
  dialog.activeSelf=False | CurrentState=Combat (불변) | IsExtraRoundActive=True | OnBattleWin=0  => True
== DoD③ 확인→승리 종료 ==
  (확인전 dialog open=True) dialog.activeSelf=False | CurrentState=BattleWin | OnBattleWin=1 | IsExtraRoundActive=False | exitBtn.activeSelf=False  => True
== DoD③ 연타 거부 ==
  재확인 후 OnBattleWin=1 (증가 없음) | CurrentState=BattleWin 유지  => 중복 승리 차단 True
== 가드: 비-엑스트라 인텐트 호출 (fail-loud) ==
  CurrentState=Combat (불변, BattleWin 아님) | OnBattleWin=0  => 정규 오종료 차단 True
[restore] CurrentState=Maintenance RoundIndex=1 IsExtraRoundActive=False dialog=False exitBtn=False
```
- ② `OnClickClearAndExit` → 확인 다이얼로그 노출. **PASS.**
- ④ `OnClickCancelExit` → 다이얼로그 닫힘, 상태·엑스트라 진행 불변, 승리 신호 없음. **PASS.**
- ③ `OnClickConfirmExit` → 다이얼로그 닫힘 + `ConfirmExtraClearAndExit` 로 `BattleWin` 전이 + `OnBattleWinEventDto` 발행(정산 신호) + `IsExtraRoundActive` 내려가 `exitButtonRoot` 숨김. **PASS.**
- ③ 연타: 이미 종료 후 재확인·인텐트 재호출은 승리 이벤트 미증가(1 유지)·상태 유지. **중복 승리 차단 PASS.**
- 가드/⑤: 비-엑스트라(정규)에서 인텐트 호출 시 승리 종료로 전이하지 않음(정규 전장 오종료 차단). **PASS.**

## S-3. fail-loud 로그 확인 (read_console, error)
```
[RoundManager] '클리어 확정 후 퇴장'이 부적합 상태에서 호출되었다(엑스트라=True, 이미종료=True, RoundIndex=5). 승리 종료로 전이하지 않는다.
[RoundManager] '클리어 확정 후 퇴장'이 부적합 상태에서 호출되었다(엑스트라=True, 이미종료=True, RoundIndex=5). 승리 종료로 전이하지 않는다.
[RoundManager] '클리어 확정 후 퇴장'이 부적합 상태에서 호출되었다(엑스트라=False, 이미종료=False, RoundIndex=0). 승리 종료로 전이하지 않는다.
```
- 연타 2건(이미종료=True)·비-엑스트라 1건(엑스트라=False)이 실제 `Debug.LogError` 로 남음 → 부적합 호출을 **조용히 넘기지 않고 fail-loud** 로 드러냄. **PASS.**

## 결론
- DoD① / ② / ③ / ④ / ⑤ — **전부 통과**. 지적 0건.
- ⑤ 회귀: 정규 회차 진행 시 `IsExtraRoundActive` 미점등·정규 오종료 차단 확인. 본 패치는 `OnRoundLose`·`RemainingFailCount` 등 정규/패배 경로를 변경하지 않음(코드 확인, Task-8 검증분 유지) — 추가 회귀 위험 없음.
- 정리: Play 종료(is_playing=false), 구독 해제, 런타임 상태(_currentState·RoundIndex·IsExtraRoundActive)·다이얼로그 원복.
- 비고: UI 매니저 콜백(onClick 대상 public 메서드) 직접 구동으로 검증. "승리 종료" 후 실제 정산은 SubFeature-28 범위라 종료 상태 전이 + 정산 신호 발행까지 확인.
