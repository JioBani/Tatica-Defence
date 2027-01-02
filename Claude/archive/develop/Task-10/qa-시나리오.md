# QA 시나리오 — Task-10 정규 패배 임계·임무 실패 종료·재도전/로비

> 재실행 가능한 라이브 검증 절차. Battle 씬 Play 진입 전제.
> DoD(Req-183/184/161): ①정규 패배 누적 2회 미실패·3회째 임무 실패(BattleLose) 종료 / ②종료 화면 재도전·로비 2버튼 / ③재도전=같은 전장 처음부터 재시작(전투 씬 재로드 리셋, 전장 보존, 특성/시너지 재랜덤)+teardown NRE 0 / ④로비=전장 선택 화면 이동 / ⑤엑스트라 규칙·임무완수 회귀 없음.

## 환경 / 제약

- 변경: `RoundManager.MaxFailCount 2→3`, `BattleLoseUiManager`(재도전 `OnRetryButtonClick`=전장 유지 `LoadScene("Battle")` / 로비 `OnLobbyButtonClick`=`ClearAll`+`LoadScene("BattleFront")`), 전투 전용 SceneSingleton 씬 수명 정정(교차씬 유지 해제 → 재로드 자연 리셋; SceneDataManager는 전장 보존 위해 교차씬 유지 예외).
- **공유 Unity 에디터 충돌 주의**: `test` 멤버의 run_tests(PlayMode)가 같은 에디터 Play 모드를 점유·씬 재로드하면 QA execute_code 세션이 frameCount 0으로 리셋되고 SceneDataManager도 초기화됨. → test 에 코디네이션(내 QA 중 run_tests 보류) 요청 후 진행. Play 진입 전 `set_active_instance` 로 인스턴스 고정, `is_playing`·frameCount>0·`SceneDataManager.Instance!=null` 준비 가드.
- `RoundManager` 는 씬 오브젝트라 재로드로 새 인스턴스가 되어 초기화 → **fresh-start RoundIndex=1**(Start→StartRound→Maintenance 진입 시 IncrementRoundIndex 0→1). "리셋됨"의 기준값은 0이 아니라 1(이 프로젝트 정상 시작값).

## 스텝

### S-1. DoD① 임계 3 (RoundManager, 동기)
`MaxFailCount==3`. `RoundFailCount.Value` 를 바꿔 `IsMissionFailed`/`RemainingFailCount` 판독: fails 1→(false,2), 2→(false 재도전,1), 3→(true 임무실패,0). 종단: fails=2에서 정규 전투 패배 접수(OnRoundLoseEventDto) → RoundLose(누적 3) → async → `BattleLose`.

### S-2. DoD② 종료 화면 2버튼 (씬 배선)
`BattleLoseUiManager.gameOverPanel`(BattleLosePanel) 하위 Button 2개의 onClick 지속호출 검사 → `OnRetryButtonClick@BattleLoseUiManager`, `OnLobbyButtonClick@BattleLoseUiManager`.

### S-3. DoD③ 재도전 재로드 리셋 + NRE 0 ★
`read_console clear` → bfInstanceID 기록 + RoundIndex=2/RoundFailCount=1(비초기값) 세팅 → `OnRetryButtonClick()`(LoadScene Battle) → 재로드 후: RoundIndex=**1**(fresh, 세팅한 2 아님)·RoundFailCount=0(세팅한 1 아님) → 리셋; bfInstanceID 동일(전장 보존); SceneDataManager/RoundManager 각 1개(중복 없음). `read_console types=[error]` → 게임 NRE/에러 0(MCP 인프라 로그만). "SceneDataManager duplicate detected"는 Warning/Log(설계상 교차씬 유지 예외의 자기 파괴 = 전장 보존 기제).

### S-4. DoD④ 로비 이동 (씬 전환)
`OnLobbyButtonClick()` → `activeScene=="BattleFront"` + `selectedBattlefield.Get()==null`(ClearAll — 재도전의 전장 보존과 유일 분기점).

### S-5. DoD⑤ 회귀 (동기)
엑스트라 RemainingFailCount==0(MaxFailCount 3 무관), 엑스트라 패배→BattleWin, 엑스트라 퇴장 인텐트→BattleWin(Task-8/9 규칙 유지).

## 판정 매핑

| DoD | 방법 | 결과(2026-07-12) |
|-----|------|------|
| ① 정규 임계 3(2 미실패·3 종료) | S-1 | PASS |
| ② 종료 화면 재도전·로비 2버튼 | S-2 | PASS |
| ③ 재도전 재시작(리셋·전장보존)+NRE 0 | S-3 | PASS |
| ④ 로비 전장 선택 이동 | S-4 | PASS |
| ⑤ 엑스트라/임무완수 회귀 없음 | S-5 (+ 코드상 해당 경로 미변경) | PASS |

## 정리
- Play 종료(is_playing=false). 재도전/로비는 씬 재로드·전환이라 런타임 원복 불필요(Play 종료로 리셋). S-1/S-5 리플렉션 세팅은 try/finally 원복.
- test 에 QA 종료 신호(run_tests 재개 허용).

## 관측면 한계 / 보완
- 재도전의 "특성/시너지 재랜덤"은 소환수·로스터 셋업 의존이라 개별 값 대조는 미수행 → 재로드 리셋 기제(전투 싱글톤 중복 로그 없음=씬 한정화 적용, RoundManager fresh, NRE 0)로 구조 확인. 딥 특성 대조는 리플렉션 하네스 범위 밖.
- 실제 버튼 픽셀 클릭이 아니라 onClick 대상 public 콜백 직접 호출 + 씬/상태 관측(onClick 배선은 S-2 에서 지속호출로 확인).
