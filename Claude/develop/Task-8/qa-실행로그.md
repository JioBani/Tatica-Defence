# QA 실행 로그 — Task-8 엑스트라 라운드 패배 규칙

실행: 2026-07-12 / 대상: DoD①(엑스트라 잔여 패배 0 취급) · DoD②(엑스트라 첫 패배 즉시 전장 종료·승리 정산 전이) · DoD③(정규 패배 규칙 불변 회귀)
매체: Battle 씬 Play 진입, `execute_code` 로 실제 `RoundManager` 프로퍼티/전이 직접 구동 + `GlobalEventBus` 이벤트 발행(동기)·`OnBattleWinEventDto` 구독 캡처.

## 환경 스냅샷
```
Battlefield='개성 방어전' normalRounds=5 MaxFailCount=2
isPaused=False frameCount=16260
```

## S-1. DoD① RemainingFailCount (엑스트라=0 취급, 누적 무관)
```
[정규 RoundIndex=0 fails=0] Remaining=2 (exp 2) ordinal=-1
[정규 RoundIndex=0 fails=1] Remaining=1 (exp 1)
[정규 RoundIndex=0 fails=2] Remaining=0 (exp 0, IsMissionFailed=True)
[엑스트라 RoundIndex=5 fails=0] Remaining=0 (exp 0) ordinal=0
[엑스트라 fails=1(누적있음)] Remaining=0 (exp 0, 누적무관)
[엑스트라 서수3 fails=2] Remaining=0 (exp 0) ordinal=3
[restore] RoundIndex=1 RoundFailCount=0
```
- 판정: 엑스트라 구간(CurrentExtraOrdinal≥0)은 **정규에서 누적된 패배 횟수와 무관하게 RemainingFailCount=0**. 정규 구간은 종전대로 `MaxFailCount − RoundFailCount`(2/1/0). 정규의 0(fails=2)은 `IsMissionFailed=True`(임무 실패)로 의미가 구분됨 — 엑스트라의 0(승리 정산 예정)과 다름. **DoD① PASS.**

## S-2. DoD②/③ OnRoundLose 분기 (이벤트 발행 동기 구동)
```
== 2-extra (Combat + 엑스트라서수0 + OnRoundLose) ==
  CurrentState=BattleWin (기대 BattleWin) | RoundFailCount=0 (기대 0: RoundLose 건너뜀·미증가) | OnBattleWin 발행=1 (기대>=1)
  => 엑스트라 첫 패배 즉시 전장종료(승리정산)·실패아님? True
== 2-normal 회귀 (Combat + 정규 + OnRoundLose) ==
  CurrentState=RoundLose (기대 RoundLose) | RoundFailCount=1 (기대 1) | OnBattleWin 발행=0 (기대 0)
  => 정규 패배 규칙 불변(RoundLose·패배증가)? True
== 2-guard (Maintenance + OnRoundLose) ==
  CurrentState=Maintenance (기대 Maintenance 불변) | 전이없음? True
[restore] CurrentState=Maintenance RoundIndex=1 RoundFailCount=0 _isRetry=False
```
- 2-extra 판정: 엑스트라 구간 전투 중 패배 신호 접수 → **RoundLose(실패·재도전)를 거치지 않고 곧바로 `BattleWin`(전장 종료·승리 정산)** 로 전이. `RoundFailCount` 미증가(=재도전 경로 건너뜀·실패 아님) + `OnBattleWinEventDto` 발행(정산·이탈 신호 = SubFeature-28 입력). **DoD② PASS.**
- 2-normal 판정: 정규 구간 패배는 종전대로 `RoundLose` + 누적 패배 증가(1), 승리 신호 없음. **DoD③(정규 규칙 불변) PASS.**
- 2-guard 판정: 비-전투(Maintenance) 패배 신호는 무시(전이·증가 없음) — `OnRoundLose` 가 Combat 에서만 작동하는 기존 가드 불변.

## 결론
- DoD① / DoD② / DoD③ — **전부 통과**. 지적 0건.
- 정리: Play 종료(is_playing=false), 구독 해제, 런타임 상태(_currentState·RoundIndex·RoundFailCount·_isRetry) 원복.
- 비고: 본 검증은 SO 주입·async 없이 실제 `RoundManager` 전이를 이벤트 발행으로 동기 구동해 종단 관측. "즉시 전장 종료" 후의 실제 정산(보상 배수·종료 화면)은 SubFeature-28 범위라 승리 정산 종료 상태 전이 + 정산 신호 발행까지 확인.
