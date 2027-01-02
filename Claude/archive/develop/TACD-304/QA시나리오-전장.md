# QA 시나리오 — 전장 (해피패스 · 단일 플레이 · 2라운드)

> 작성: `qa-scenario` 멤버 · 2026-06-06
> 근거: 기획서 `00 기획서.md` 3.1.2, `07 게임 시스템 기획서.md` 1~6장
> 상위: [QA자동화-요구사항정리.md](QA자동화-요구사항정리.md)

---

## 목적

QA를 통과시키려는 게 아니라, **한 전장을 사람이 플레이하는 동안 일어나는 모든 원자적 동작을 순서대로 빠짐없이 나열**해, 각 동작이 요구하는 **QA 커맨드(입력/관측/셋업/출력)를 분리·도출**하는 것이 목적이다. 그래서 동작을 최대한 잘게 끊는다.

**범위**: 전장 진입부터 라운드 2 전투 종료까지. 하나의 연속 플레이. 해피패스만.

**표기**: `[입력]` 플레이어 조작 · `[관측]` 화면에서 읽는 값 · `[출력]` 스크린샷 · `[셋업]` 상황 강제(QA 치트). `★` = 본래 드래그 조작(D-4 잠재 공백). `도출 커맨드` = 그 동작에 필요한 `QaApi` 메서드(제안명).

> `⚠️미구현` = 현재 게임에 해당 기능이 아직 없음 → **지금은 무시**(시나리오엔 남겨두고, 구현되면 활성).

---

## 단일 플레이 시나리오

### 〔준비〕 전장 입장 전

| # | 사용자 동작 | 분류 | 도출 커맨드 |
|---|------------|------|-----------|
| 1 | 출전 편성에 소환술사 4명이 선택돼 있다 (소환수 풀 24체 확정) | [셋업] | `SetupLoadout(summonerIds[4])` |
| 2 | 특정 전장이 로드돼 인게임 씬이 떠 있다 | [셋업] | `LoadBattle(stageId)` |
| 3 | 게임 루프가 도는 플레이모드에 들어가 있다 | [셋업] | (UnityMCP `manage_editor` Play) |

### 〔진입〕 전장 초기 상태 확인

| # | 사용자 동작 | 분류 | 도출 커맨드 |
|---|------------|------|-----------|
| 4 | 전장 화면이 뜨고 현재 페이즈가 **정비**임을 확인 | [관측] | `GetBattleState().phase` |
| 5 | **라운드 번호 / 정규 총수**(1 / N) 확인 | [관측] | `GetBattleState().round` |
| 6 | **잔여 패배 횟수**(3) 확인 | [관측] | `GetBattleState().livesLeft` |
| 7 | **출격 모듈**이 자동 적용된 결과(시작 보너스) 확인 ⚠️미구현 | [관측] | `GetBattleState().appliedModules` |
| 8 | 현재 **마나** 확인 | [관측] | `GetBattleState().mana` |
| 9 | **다음 마나 수입**(기본+이자) 확인 | [관측] | `GetBattleState().nextManaIncome` |
| 10 | 초기 **배치 상한**(3) 확인 | [관측] | `GetBattleState().placementCap` |
| 11 | 각 레인 끝 **소환술사 4명** 위치·HP 확인 | [관측] | `GetSummonerState()` |
| 12 | **시너지 정보 UI 열기** ⚠️미구현 | [입력] | `OpenSynergyPanel()` |
| 13 | 출전 4술사의 **심상 효과**(메인+글로벌) 확인 | [관측] | `GetSynergyState().moods` |
| 14 | 이번 전장 **5개 소환수 특성**과 배정 대상 확인 ⚠️미구현 | [관측] | `GetSynergyState().traits` |
| 15 | 시너지 **임계치 진행**(전원 0) 확인 | [관측] | `GetSynergyState().thresholds` |
| 16 | **시너지 정보 UI 닫기** ⚠️미구현 | [입력] | `CloseSynergyPanel()` |
| 17 | 화면 스크린샷 | [출력] | `Screenshot()` |

### 〔라운드 1 · 정비〕 소환 → 배치 → 터미널 조작

| # | 사용자 동작 | 분류 | 도출 커맨드 |
|---|------------|------|-----------|
| 18 | **웨이브 프리뷰**로 이번 라운드 침략자 종류·수 확인 ⚠️미구현 | [입력]+[관측] | `GetWavePreview()` |
| 19 | **소환 터미널 열기** | [입력] | `OpenTerminal()` |
| 20 | **소환 후보 4개 목록**(종류·성급) 확인 | [관측] | `GetTerminalState().slots` |
| 21 | 각 후보의 **소환 비용**(1성 1마나) 확인 | [관측] | `GetTerminalState().slots[i].cost` |
| 22 | 소환 후보 **0번 탭해 소환** | [입력] | `SummonUnit(slotIndex:0)` |
| 23 | **마나 차감** 확인 | [관측] | `GetBattleState().mana` |
| 24 | 소환수가 **대기석에 입성**한 것 확인 | [관측] | `GetBenchState()` |
| 25 | (합성 노리고) **재스캔으로 같은 소환수를 띄워 소환**하기를 반복해 동일 종류 3개 확보 — 터미널 4칸은 균등 랜덤이라 원하는 종류가 매번 있지 않으므로 재스캔이 필요 | [입력] | `Rescan()` + `SummonUnit(slotIndex)` |
| 26 | **대기석 점유 상태**(8슬롯 중) 확인 | [관측] | `GetBenchState().occupied` |
| 27 | ★대기석 소환수를 **그리드 칸(레인r, 열c)으로 드래그 배치** | [입력] | `PlaceUnit(unitId, lane, col)` |
| 28 | 그리드에 소환수가 **놓인** 것(위치·성급) 확인 | [관측] | `GetGridState()` |
| 29 | **배치 수 ≤ 배치 상한** 확인 | [관측] | `GetGridState().placedCount` |
| 30 | 배치한 소환수가 속한 **소환술사의 심상 효과 인디케이터(카운트)가 올라가는지** 확인 (배치 시 시너지 재계산) | [관측] | `GetSynergyState().thresholds` |
| 31 | ★그리드 소환수를 **다른 칸으로 이동**(드래그) | [입력] | `MoveUnit(from, to)` |
| 32 | ★두 소환수 **위치 스왑**(점유 칸으로 드래그) | [입력] | `MoveUnit(from, to)` |
| 33 | ★소환수를 **상점 영역으로 드래그해 환원**(판매) | [입력] | `SellUnit(unitId)` |
| 34 | 환원으로 **마나 회수**(1성 1마나) 확인 | [관측] | `GetBattleState().mana` |
| 35 | **재스캔 버튼 탭** → 목록 재구성 | [입력] | `Rescan()` |
| 36 | 재스캔 **비용 마나 차감** 확인 | [관측] | `GetBattleState().mana` |
| 37 | 재스캔 후 **새 4목록** 확인 | [관측] | `GetTerminalState().slots` |
| 38 | **스캔 잠금 버튼 탭** | [입력] | `ToggleScanLock()` |
| 39 | **스캔 잠금 상태** 확인 | [관측] | `GetTerminalState().scanLocked` |
| 40 | **배치 상한 증가 버튼 탭** | [입력] | `IncreasePlacementCap()` |
| 41 | **비용 차감 + 상한 증가(3→4)** 확인 | [관측] | `GetBattleState().placementCap` |
| 42 | **소환 터미널 닫기** | [입력] | `CloseTerminal()` |
| 43 | 정비 완료 스크린샷 | [출력] | `Screenshot()` |
| 44 | **전투 시작 버튼 탭** | [입력] | `StartCombat()` |

### 〔라운드 1 · 전투〕 자동 전투 관전

| # | 사용자 동작 | 분류 | 도출 커맨드 |
|---|------------|------|-----------|
| 45 | 페이즈가 **전투**로 전환 확인 | [관측] | `GetBattleState().phase` |
| 46 | 침략자가 **레인 끝에 스폰**(종류·레인·위치) 확인 | [관측] | `GetCombatState().aggressors` |
| 47 | **남은 침략자 수** 확인 | [관측] | `GetCombatState().remaining` |
| 48 | 침략자 **진군**(위치 변화) 확인 | [관측] | `GetCombatState().aggressors[*].position` |
| 49 | 소환수가 **사거리 내 최근접 적 타겟·공격** 확인 | [관측] | `GetCombatState().units[*].target` |
| 50 | 적 **HP 감소** 확인 | [관측] | `GetCombatState().aggressors[*].hp` |
| 51 | 적 **처치**되어 사라짐 확인 | [관측] | `GetCombatState().remaining` |
| 52 | 소환수 피격 → **HP 감소 / 다운** 확인 | [관측] | `GetCombatState().units[*].hp/.downed` |
| 53 | (감시) 침략자 레인 끝 도달 시 **술사 HP 감소** 확인 | [관측] | `GetSummonerState()[*].hp` |
| 54 | 전투 중 스크린샷 | [출력] | `Screenshot()` |
| 55 | **전멸 → 전투 승리 → 정비 전환** 확인 | [관측] | `GetCombatState().result` |

### 〔라운드 2 · 정비〕 이자 → 합성 → 전술지원

> 소환·배치·터미널 조작(19~42)은 1라운드와 동일하게 반복 가능. 여기선 **2라운드에서 새로 등장하는 동작**만 이어 적는다.

| # | 사용자 동작 | 분류 | 도출 커맨드 |
|---|------------|------|-----------|
| 56 | **라운드 카운터 2**로 증가 확인 | [관측] | `GetBattleState().round` |
| 57 | **마나 지급 + 이자**(0~3) 확인 | [관측] | `GetBattleState().mana / .lastInterest` |
| 58 | (잠금 안 했으면) 터미널 **자동 재스캔** 확인 | [관측] | `GetTerminalState().slots` |
| 59 | 모든 소환수 **HP 전부 회복** 확인 | [관측] | `GetGridState()[*].hp` |
| 60 | 스킬 **쿨다운 초기화** 확인 | [관측] | `GetGridState()[*].skillCooldown` |
| 61 | (셋업) 합성용 **동일 1성 소환수 3개 강제 확보** | [셋업] | `GiveUnit(unitId, count:3, star:1)` |
| 62 | 3개 모이면 **자동 합성 → 2성 승급** 확인 | [관측] | `GetGridState()` 성급 변화 |
| 63 | 합성 결과가 **가장 왼쪽 위 재료 위치**에 생성 확인 | [관측] | `GetGridState()` 위치 |
| 64 | (있으면) **연쇄 합성** 확인 — *현재 범위 외, 무시* | [관측] | `GetGridState()` |
| 65 | 승급으로 **기본 스탯 강화** 확인 | [관측] | `GetUnitStats(unitId)` |
| 66 | (셋업) **전술 지원 등장 강제** ⚠️미구현 | [셋업] | `ForceTacticalSupport()` |
| 67 | 전술 지원 **3택1 UI 등장** 확인 ⚠️미구현 | [관측] | `GetTacticalSupportState()` |
| 68 | **3개 후보 효과** 확인 ⚠️미구현 | [관측] | `GetTacticalSupportState().options` |
| 69 | **새로고침 버튼 탭** → 재추첨 ⚠️미구현 | [입력] | `RerollTacticalSupport()` |
| 70 | 새로고침 **비용(마나, 누를 때마다 2배)** 차감 확인 ⚠️미구현 | [관측] | `GetBattleState().mana` |
| 71 | 후보 **1개 선택(탭)** ⚠️미구현 | [입력] | `SelectTacticalSupport(optionIndex)` |
| 72 | 선택 효과 **적용**(스탯/자원 변화) 확인 ⚠️미구현 | [관측] | `GetActiveTacticalSupports()` |
| 73 | ★승급/추가 소환수 **그리드 재배치**(드래그) | [입력] | `PlaceUnit` / `MoveUnit` |
| 74 | **전투 시작 버튼 탭** | [입력] | `StartCombat()` |

### 〔라운드 2 · 전투〕 (45~55와 동일 구조)

| # | 사용자 동작 | 분류 | 도출 커맨드 |
|---|------------|------|-----------|
| 75 | 라운드 1 전투(45~55)와 **동일 반복** 관측 | [관측]/[출력] | (재사용) |
| 76 | 전투 중 **전술 지원 효과 반영**된 데미지/자원 확인 | [관측] | `GetCombatState()` (값만 변화) |
| 77 | 2라운드 전투 승리 → 정비 전환 확인 | [관측] | `GetBattleState().phase` |

---

## 추가 검토 / 반영 대기

- ✅ 시너지: 소환술사 심상 효과로 인디케이터(카운트)가 올라가는지 → **30번에 반영**

---

## 검토 요청 포인트 — 해소됨 (define 결정, 2026-06-06)

1. ✅ **드래그(★)** — `PlaceUnit`·`MoveUnit`·`SellUnit`은 research C-3 실측대로 `Draggable2D.MoveToDropZone(zone)`로 **좌표·실제 드래그 없이** 구현(IDropRule 규칙 통과). D-4 "터치 드래그 공백"이 이걸로 메워짐. 식별 헬퍼((lane,col)→`DropZone2D`, unitId→`Draggable2D`)가 짝. → 새 입력 메커니즘 불필요.
2. ✅ **폴링 관측** — 도구는 **온디맨드 압축 스냅샷(`GetCombatState`)만** 제공, 폴링 빈도는 에이전트 책임(D-1). 도구가 자동 루프 안 함. 반환은 평탄·간결(PR-1).
3. ✅ **UI 토글** — 상태는 매니저(`MarketManager`·`SynergyManager`)에 있으므로 `GetTerminalState`/`GetSynergyState`는 **패널을 안 열어도 직접 읽음**(관측은 패널 독립). `OpenTerminal`/`CloseTerminal`은 "플레이어 입력" 커맨드로 유지하되 관측 전제는 아님. `SummonUnit`/`Rescan`이 터미널 열림을 요구하는지는 impl이 코드 확인(요구 안 하면 Open/Close는 UI 검증용으로 후순위). `OpenSynergyPanel`은 ⚠️미구현이라 defer.
4. ✅ **범위 경계** — 출전 편성=`SetupLoadout`(셋업)로만, 전장 플레이만 시나리오화 — 확정.

> ⚠️미구현(출격모듈/시너지UI/소환수특성/웨이브프리뷰/전술지원)·연쇄합성은 그대로 defer. 전장 외 시나리오(메타·결과화면 등)는 필요 시 별도 의뢰로 재개.
