# QA 시나리오 — Task-8 엑스트라 라운드 패배 규칙

> 재실행 가능한 라이브 검증 절차. Battle 씬 Play 진입 전제.
> DoD(Req-164): ①엑스트라 구간 잔여 패배 0 취급(누적 무관) / ②엑스트라 첫 전투 패배 시 라운드 실패·재도전 건너뛰고 즉시 전장 종료(승리 정산) 전이(실패 아님) / ③정규 구간 패배 규칙 불변(회귀).

## 환경 / 제약

- 변경 지점은 `RoundManager` 두 곳: `RemainingFailCount`(엑스트라면 0), `OnRoundLose`(Combat 중 엑스트라면 `BattleWin`, 정규면 `RoundLose`).
- **핵심 이점**: `OnRoundLose → RequestStateChange` 는 **동기** → Task-7/11 의 async(무장/판독 2호출)가 불필요. `OnRoundLoseEventDto` 를 `GlobalEventBus` 로 발행하면 전이가 즉시 완료돼 **단일 execute_code 호출에서 종단 관측**.
- **SO 주입 불필요**: 두 규칙의 판별은 `CurrentExtraOrdinal>=0`(= `RoundIndex >= Rounds.Count`) 하나. `extra.enabled` 를 보지 않으므로 `RoundIndex` 백킹필드만 세팅하면 엑스트라 구간을 재현. → SO 오염 리스크 없음(런타임 상태만, Play 종료로 리셋 + 명시 원복).
- 조작: `RoundIndex`(백킹필드)·`_currentState`(StateBaseController 베이스 private, 리플렉션 — notify 없이 Combat 세팅해 부작용 차단)·`RoundFailCount.Value`(public)·`_isRetry`. try/finally 원복.

## 스텝

### S-1. DoD① RemainingFailCount (단일 호출, 리플렉션 세팅)
`RoundIndex`·`RoundFailCount.Value` 를 바꿔가며 `RemainingFailCount` 판독:
- 정규(RoundIndex=0): fails 0→2, 1→1, 2→0(단, `IsMissionFailed=True` — 임무 실패 의미).
- 엑스트라(RoundIndex≥normalCount): fails 0/1/2 모두 **0**(누적 무관), 서수0·서수3 공통.

### S-2. DoD②/③ OnRoundLose 분기 (단일 호출, 이벤트 발행 동기 구동 + OnBattleWin 캡처)
`_currentState` 세팅 후 `GlobalEventBus.Publish(new OnRoundLoseEventDto())`:
- **2-extra**: Combat + 엑스트라서수0 → `CurrentState==BattleWin`, `RoundFailCount==0`(RoundLose 건너뜀·미증가), `OnBattleWinEventDto` 발행≥1(승리 정산 신호). = 즉시 전장 종료·실패 아님.
- **2-normal(회귀)**: Combat + 정규 → `CurrentState==RoundLose`, `RoundFailCount==1`(증가), OnBattleWin 0. = 정규 패배 규칙 불변.
- **2-guard**: Maintenance(비-전투) + OnRoundLose → 전이 없음(OnRoundLose 는 Combat 에서만 작동).

## 판정 매핑

| DoD | 방법 | 결과(2026-07-12) |
|-----|------|------|
| ① 엑스트라 잔여 패배 0 취급 | S-1 (엑스트라 fails 무관 0) | PASS |
| ② 엑스트라 첫 패배 즉시 전장 종료(승리 정산) | S-2 2-extra (BattleWin·미증가·OnBattleWin) | PASS |
| ③ 정규 패배 규칙 불변(회귀) | S-2 2-normal + 2-guard | PASS |

## 정리
- Play 종료(`is_playing=false`). OnBattleWin 캡처 구독 해제, `_currentState`·`RoundIndex`·`RoundFailCount`·`_isRetry` 원복(런타임 상태라 Play 종료로도 리셋).

## 관측면 한계 / 보완
- "즉시 전장 종료(승리 정산)"의 실제 정산(보상 배수·종료 화면)은 SubFeature-28 소관·범위 밖 → 본 QA 는 승리 정산 종료 상태(`BattleWin`)로의 전이 + 정산 신호(`OnBattleWinEventDto`) 발행까지 확인.
- 라운드 상태·전이 관측 QA 커맨드 부재로 `RoundManager` 표면을 execute_code 로 직접 관측/구동(개선점 B-3 GetRoundState 재확인).
