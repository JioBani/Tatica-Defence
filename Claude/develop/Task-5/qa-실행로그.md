# QA 실행 로그 — Task-5 최근접 타겟 우선순위

실행: 2026-07-12 (라이브 검증 완료본)
대상: DoD-S1(사거리 내 최근접 선정) / DoD-S2(타겟 다운 시 다음 최근접 재타겟) + 3 재타겟 배선(최초 획득·사거리 이탈·타겟 다운)·비교체 가드

---

## 0. 환경 해결 경위 (조용한 스킵 아님)

초기 라이브 검증 블로커 2건 → 해결:
1. **QA 게이트웨이 도구 미노출** — 원인: `~/.claude.json` 이 프로젝트 경로 대소문자 드리프트로 이중 등록되고 MCP 서버 버전이 9.4.4/9.6.8 로 어긋나, 구서버가 Unity 커스텀 도구(`qa_index/qa_call/qa_await`)를 안 실어줌. 조치: 두 스코프를 9.6.8(Unity 패키지와 일치)로 통일 → 세션 재시작 → `manage_tools sync` → 게이트웨이 도구 노출 확인.
2. **Play/전장** — `manage_editor{action:play}` 로 Play 진입, Battle 씬 전장 진입 확인(GetBattleState: Maintenance→전투 구동).

## 1. 무대 셋업 (QA 엔드포인트)

- `GetBattleState` → phase=Maintenance, round=1, mana=1000, placementLimit=3.
- `SummonUnit{slotIndex:0}` → 석궁병(정의 304, 원거리) 대기석 진입. instanceId=-36900, health 10000.
- `PlaceUnit{-36900, {lane:1, column:4}}` → 전장 (world -1.5, 1.0) 배치.
- `StartCombat` → 전투 진입. (조직적 관측에서 석궁병이 침략자 #-36538 을 획득해 Attack 상태로 교전 → **최초 획득 배선 OnTriggerEnter2D→TryAcquireTarget 이 실동작함을 라이브로 확인**.)

## 2. 결정적 통합 검증 (execute_code, 실제 Attacker 경로 구동)

조직적 전투는 진행이 빨라 "다수 침략자 동시 사거리" 순간을 안정적으로 못 잡음(+ ForceSpawnAggressor 미구현). 그래서 `Time.timeScale=0` 프리즈 상태에서 **실물 `Attacker` 컴포넌트의 진짜 메서드**(`TryAcquireTarget`/`OnTriggerEnter2D`/`OnTriggerExit2D`/`IStateListener.OnStateRun`)를 제어 입력(실제 Victim 3개를 거리 3/1/2 로 배치, 최근접이 목록 첫 번째가 아니게)으로 구동해 판정. 관측은 실제 `_victim`(공개 Victim)·`_victimsInRange`(리플렉션)·`OnTargetEnter/Exit` 이벤트 카운트. 종료 시 위치·fraction·상태·리스트·timeScale 전부 원복.

관측 스냅샷 원문:
```
IDs: c1(far3)=#-36390 c2(near1)=#-36312 c3(mid2)=#-36574

A.before victim=NULL list=[#-36390@3.00,#-36312@1.00,#-36574@2.00]
A.after  victim=#-36312 list=[#-36390@3.00,#-36312@1.00,#-36574@2.00] | OnTargetEnter=1
A[DoD-S1 nearest-of-multiple]: PASS (목록 첫 c1(dist3) 아닌 c2(dist1) 선정 → 진입순서 아닌 거리 기준)

B.before(c2 Downed) victim=#-36312 list=[#-36390@3.00,#-36312@1.00(Downed),#-36574@2.00]
B.after  victim=#-36574 list=[#-36390@3.00,#-36574@2.00] | OnTargetExit=1 OnTargetEnter=1 c2removed=True
B[DoD-S2 downed->next-nearest via OnStateRun]: PASS (다운된 c2 제거 후 남은 최근접 c3(dist2) 재타겟)

C.before(c1→0.5, victim=c3) victim=#-36574 list=[#-36390@0.50,#-36574@2.00]
C.after  victim=#-36574 list=[#-36390@0.50,#-36574@2.00,#-36390@0.50] | OnTargetEnter=0
C[no-switch guard]: PASS (더 가까운 c1(0.5) 진입해도 타겟 c3 불변, 재선정 안 함)

D.before(exit c3) victim=#-36574 list=[#-36390@0.50,#-36574@2.00,#-36390@0.50]
D.after  victim=#-36390 list=[#-36390@0.50,#-36390@0.50] | OnTargetExit=1 OnTargetEnter=1
D[range-exit -> nearest of remaining via OnTriggerExit2D]: PASS (타겟 이탈 후 남은 최근접 c1(0.5) 재선정)

E.before victim=NULL list empty; enemy #-36390 at dist 1.5 enters
E.after  victim=#-36390 addedToList=True OnTargetEnter=1
E[initial acquisition via OnTriggerEnter2D when no target]: PASS

SUMMARY: A=PASS B=PASS C=PASS D=PASS E=PASS
RESTORED (positions/fraction/state/list/victim/timeScale).
```

## 3. 판정 매핑

| 항목 | 완료정의/체크리스트 | 실제 경로 | 결과 |
|------|---------------------|-----------|------|
| A | DoD-S1 (여럿 중 최근접) | `TryAcquireTarget` | PASS |
| B | DoD-S2 (다운 후 다음 최근접) + 배선(타겟 다운) | `IStateListener.OnStateRun` | PASS |
| C | 체크리스트4 (보유 중 비교체) | `OnTriggerEnter2D` (guard `_victim==null`) | PASS |
| D | 체크리스트3 (이탈 후 최근접) + 배선(사거리 이탈) | `OnTriggerExit2D` | PASS |
| E | 배선(최초 획득) | `OnTriggerEnter2D` (no target) | PASS |
| (조직적) | 배선(최초 획득) 라이브 | 실전투 획득→Attack | 확인 |

## 4. 보조 — 서비스 단위 테스트 (Edit 모드)

`run_tests` EditMode `Tests.Editor.NearestTargetSelectorTests` → **7/7 PASS** (순수 선정 서비스: 최근접·단일·빈목록 null·tie-break·널 계약·다운제거후 다음최근접·이탈후 최근접).

## 5. 결론

- DoD-S1 / DoD-S2 / 3 재타겟 배선(최초·이탈·다운) / 비교체 가드 — **전부 통과**. 지적 0건.
- 재실행: `qa-integration-test.cs`(프리즈 통합 테스트) + `run_tests` EditMode. 셋업은 §1 QA 엔드포인트 시퀀스.
