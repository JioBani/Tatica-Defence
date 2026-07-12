# QA 실행 로그 — Task-10 정규 패배 임계·임무 실패 종료·재도전/로비

실행: 2026-07-12 / 대상: DoD①(정규 패배 임계 3·3회째 임무 실패 종료) · ②(종료 화면 재도전·로비 2선택지) · ③(재도전=전투 씬 재로드 리셋+NRE 0) · ④(로비=전장 선택 이동) · ⑤(엑스트라/임무완수 회귀)
매체: Battle 씬 Play 진입, `execute_code` 로 실제 `RoundManager`·`BattleLoseUiManager` 구동 + `read_console`(NRE 확인) + `GlobalEventBus` 캡처.

## 환경 이슈 (기록)
- **공유 Unity 에디터에서 `test` 멤버 run_tests 와 충돌**: 검증 중 Play 모드가 스스로 꺼지고 frameCount 0 리셋·SceneDataManager 초기화·MCP 연결 churn 발생. editor_state 의 `tests.last_run` 으로 test 실행 흔적 확인. → `set_active_instance` 로 인스턴스 고정, test 에 "QA 중 run_tests 보류" 코디네이션 요청 후 안정화. 준비 가드(frameCount>0·SceneDataManager.Instance!=null)로 재개.

## S-1. DoD① 임계 3
```
activeScene=Battle MaxFailCount=3 (exp 3)
[정규 fails=1] IsMissionFailed=False Remaining=2
[정규 fails=2] IsMissionFailed=False (재도전 가능) Remaining=1
[정규 fails=3] IsMissionFailed=True (임무실패) Remaining=0
--- 종단 구동 ---
armed 3rd-fail: fails(before)=2 ; publish OnRoundLose → immediate CurrentState=RoundLose RoundFailCount=3 IsMissionFailed=True
결과: CurrentState=BattleLose (기대 BattleLose) RoundFailCount=3
=> 정규 누적 3회째 패배 → 임무 실패(전장 패배) 종료 전이? True
```
- 판정: 허용 패배 임계 3(2→3 정정). 누적 1·2회는 미실패(재도전 가능, Remaining>0), 3회째 패배 접수 → RoundLose 진입(누적 3) → IsMissionFailed → **BattleLose(임무 실패 종료)** 전이. **DoD① PASS.**

## S-2. DoD② 종료 화면 2버튼
```
BattleLoseUiManager 인스턴스=1  gameOverPanel=BattleLosePanel  종료화면 버튼 수=2
  [로비 버튼]  onClick=1 : OnLobbyButtonClick@BattleLoseUiManager
  [재도전 버튼] onClick=1 : OnRetryButtonClick@BattleLoseUiManager
```
- 판정: 임무 실패 종료 화면(BattleLosePanel)에 재도전·로비 두 버튼이 각각 올바른 콜백에 배선. **DoD② PASS.**

## S-3. DoD③ 재도전 재로드 리셋 + NRE 0 ★
```
PRE-RETRY  frameCount=88091 Battlefield='개성 방어전' bfInstanceID=54060 ; 세팅 RoundIndex=2 RoundFailCount=1 (비초기값)
OnRetryButtonClick() → LoadScene("Battle")
POST-RETRY activeScene=Battle
  RoundIndex=1 (fresh-start; 세팅한 2 아님) | RoundFailCount=0 (세팅한 1 아님) | RemainingFailCount=3 | IsExtraRoundActive=False
  Battlefield='개성 방어전' bfInstanceID=54060 (전장 보존)
  씬 인스턴스 수: SceneDataManager=1 RoundManager=1 (중복 없음)
--- read_console (clear 후, 재로드 경로) ---
  types=[error]: 게임 NRE/에러 0 (MCP 인프라 로그 2건만, McpLog.cs)
  Warning/Log: "SceneDataManager duplicate detected. Destroying SceneDataManager."
```
- 판정:
  - **리셋**: 재도전 전 RoundIndex=2·RoundFailCount=1 로 세팅했으나, 재로드 후 RoundIndex=1(이 프로젝트의 정상 시작값 — Start→StartRound→Maintenance 의 IncrementRoundIndex 0→1)·RoundFailCount=0 → 세팅값이 아니라 fresh 값 → **전투 씬 재로드로 라운드 진행·패배 카운트가 처음 상태로 리셋**됨.
  - **전장 보존**: bfInstanceID 54060 동일 → 선택 전장 데이터 승계(재도전=같은 전장).
  - **싱글톤 수명 정정**: 재로드 후 SceneDataManager/RoundManager 각 1개, 다른 전투 싱글톤의 "duplicate detected" 로그 없음 → 전투 전용 싱글톤은 씬 한정으로 리셋되고, 오직 SceneDataManager(전장 보존용 교차씬 유지 예외)만 duplicate 자기 파괴(=전장 보존 기제) 로그.
  - **NRE 0**: 재로드 teardown 경로에서 게임 코드 error/exception 0(error 레벨은 MCP 브리지 인프라 로그뿐). **main 강조 사항 충족.**
  - **DoD③ PASS.**

## S-4. DoD④ 로비 이동
```
PRE-LOBBY activeScene=Battle
OnLobbyButtonClick() → ClearAll + LoadScene("BattleFront")
POST-LOBBY activeScene=BattleFront (기대 BattleFront) => True
  selectedBattlefield.Get()=null (기대 null, ClearAll)
```
- 판정: 로비 → 전장 선택 화면(BattleFront) 이동 + 선택 전장 초기화(ClearAll). 재도전(전장 보존)과의 유일 분기점(전장 데이터 초기화 여부) 확인. **DoD④ PASS.**

## S-5. DoD⑤ 회귀
```
[엑스트라 RemainingFailCount] 0 (MaxFailCount 3 무관)
[엑스트라 패배] CurrentState=BattleWin RoundFailCount=0 OnBattleWin=1
[엑스트라 퇴장 인텐트] CurrentState=BattleWin OnBattleWin=1
```
- 판정: MaxFailCount 2→3 변경이 엑스트라 잔여 0·엑스트라 패배→BattleWin(Task-8)·엑스트라 퇴장 인텐트→BattleWin(Task-9) 규칙에 영향 없음. **DoD⑤ PASS.** (임무완수 발행 경로는 본 패치 미변경 — 코드 확인.)

## 결론
- DoD① / ② / ③ / ④ / ⑤ — **전부 통과**. 지적 0건.
- 특히 재도전 씬 재로드 경로 **콘솔 NRE 0** 확인(main 강조). 전투 싱글톤 씬 수명 정정이 올바르게 작동(리셋 대상은 리셋, SceneDataManager만 전장 보존용 유지).
- 정리: Play 종료(is_playing=false), test 에 QA 종료 신호. 환경: 공유 에디터 test 충돌은 코디네이션으로 해소.
