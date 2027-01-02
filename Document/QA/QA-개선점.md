# QA 개선점 (백로그)

> Task-5 라이브 QA 경험에서 도출한 QA 자동화 시스템(TACD-304) 개선 제안.
> 근거: [QA-시행착오.md](QA-시행착오.md). 관련 SSOT: `Assets/QA/Editor/qa-spec.json`, 아키텍처: `Assets/QA/README.md`.
> 작성: 2026-07-12

---

## 문제 정의

**사용자 관점(블랙박스) QA가 정식 흐름으로 성립하지 않는다.** 특히 "타겟팅" 같은 검증은 ① 적을 원하는 구도로 세팅하고 ② 유닛이 무엇을 겨누는지 관측해야 하는데, QA 계층이 둘 다 제공하지 않아 러너가 `execute_code` 리플렉션(화이트박스)으로 우회하게 된다. `execute_code`는 만능 탈출구라 "검증은 됐지만 QA 시스템으로 지원한 게 아니다"라는 착시를 만든다.

개선의 방향: **세팅 제어 + 관측 노출**을 채워 넣어 블랙박스 QA를 정식 수단으로 만든다.

---

## 우선순위 A — 세팅 제어 (블랙박스 QA의 전제)

### A-1. `ForceSpawnAggressor` 구현 ★최우선
- **무엇**: 침략자를 원하는 레인·위치(진행도)·타입으로 결정적으로 스폰.
- **왜**: DoD-S1("사거리 안 여럿 중 최근접")·DoD-S2("다운 후 다음 최근접")를 **순수 조직적 플레이로 재현**하는 유일한 열쇠. "적 2~3마리를 거리 3/1/2에, 특정 순서로 진입" 같은 구도를 만들 수 있어야 타겟팅을 사용자 관점에서 검증한다.
- **스펙 초안**:
  - `ForceSpawnAggressor(lane:int, definitionId:string, progress:number)` → `{spawned:bool, instanceId:int}`
  - `progress`(0~1)로 레인 상 위치 지정(입구=1, 본진=0 컨벤션은 `Aggressor.progress`와 일치).
- **상태**: 현재 `qa-spec.json`에 미수록(`$futureCommands`에 DEFER로 언급).

### A-2. `GiveUnit` / `ForceTerminalSlots` 구현
- **무엇**: 원하는 소환수를 대기석에 즉시 지급 / 상점 후보를 강제 구성.
- **왜**: 원하는 유닛(예: 특정 사거리의 원거리 유닛)을 결정적으로 확보. 이번엔 상점에 석궁병이 우연히 떠서 진행 가능했음(운에 의존).
- **상태**: `qa-spec.json`에 **이미 스펙 등재(`implemented:false`)** — 구현만 남음.

### A-3. `SetUnitPosition` (경량 대안)
- **무엇**: 기존 유닛(디펜더/침략자)을 지정 월드좌표로 이동.
- **왜**: A-1 스폰 제어가 무거우면, 최소한 "기존 유닛 텔레포트"만이라도 정식 커맨드로. (이번에 리플렉션으로 `transform.position`을 직접 조작한 걸 대체)
- **스펙 초안**: `SetUnitPosition(instanceId:int, worldPos:{x,y})` → `{moved:bool}`.

---

## 우선순위 B — 관측 노출 (화이트박스로 새지 않게)

### B-1. `GetCombatState`에 디펜더별 타겟 링크 추가 ★저비용·고효과
- **무엇**: 각 디펜더 DTO에 `currentTargetInstanceId`(현재 겨누는 적의 instanceId, 없으면 null) 추가.
- **왜**: 블랙박스로 "이 유닛이 무엇을 겨누는가"를 관측하는 **최소 요건**. 코드에 이미 **`Attacker.Victim` 공개 프로퍼티가 존재**하므로 DTO에 노출만 하면 됨(게임 코드 변경 0, QA→게임 단방향 유지).
- **이게 있었으면 이번 QA는 리플렉션 없이 끝났다.**

### B-2. `GetTargeting` 관측 커맨드 (타겟팅 전용)
- **무엇**: attacker마다 `{attackerInstanceId, targetInstanceId, inRangeCandidates:[{instanceId, distance, state}]}`.
- **왜**: 타겟팅 판정(최근접인가/재타겟했나/비교체했나)을 **한 번의 관측으로** 근거화. 거리·후보·선정 결과를 함께 줘 판정이 자명해짐.
- **비고**: `_victimsInRange`를 read-only 게터로 노출(리플렉션 지양, README 원칙과 일치).

---

## 우선순위 C — 시점 제어 & 진단

### C-1. `RunUntil` 조건 확장 (타겟팅 엣지)
- **무엇**: `targetChanged(defenderInstanceId)`, `aggressorEnteredRange(defenderInstanceId)` 같은 엣지 조건 추가.
- **왜**: "타겟이 바뀌는 순간"·"적이 사거리 진입한 순간"에 정확히 프리즈해 관측. 현재는 페이즈 전환·죽음 엣지뿐이라 타겟팅 순간을 못 잡음.

### C-2. QA 상태에 `editorPaused` 노출 ★삽질 방지
- **무엇**: `GetBattleState`(또는 별도 상태)에서 `Time.timeScale`과 **`EditorApplication.isPaused`**를 함께 반환.
- **왜**: 이번에 에디터가 조용히 pause라 전투가 안 흐르는 걸 한참 못 알아챔. 시뮬레이션 정지 원인을 즉시 판별.

---

## 우선순위 D — 러너 경험(문서/가드)

- **D-1.** `execute_code` C# 6(codedom) 제약을 README/지시서에 명시: 본문 `using` 금지(완전수식명), 로컬함수 금지(Func 람다), mutable 캡처는 배열 홀더. (이번에 컴파일 실패로 재작성)
- **D-2.** QA 착수 체크리스트: ① 게이트웨이 도구 노출 확인 → ② `is_playing` 확인(아니면 `manage_editor{action:play}`) → ③ `editorPaused` 확인 → ④ 세팅. 지시서 §수행 절차 앞단에 배치.
- **D-3.** `execute_code`로 실물 컴포넌트를 조작할 땐 **원본 저장 → 단일 호출 try/finally 복구** 패턴을 표준으로 문서화(스코프 분할 시 중간 실패로 상태 오염 위험).

---

## 요약 매트릭스

| ID | 개선 | 유형 | 효과 | 상태 |
|----|------|------|------|------|
| A-1 | ForceSpawnAggressor | 세팅 | 타겟팅 블랙박스 재현의 열쇠 | 미수록(신규) |
| A-2 | GiveUnit / ForceTerminalSlots | 세팅 | 결정적 유닛 확보 | 스펙 등재·미구현 |
| A-3 | SetUnitPosition | 세팅 | 경량 위치 제어 | 미수록(신규) |
| B-1 | GetCombatState 타겟 링크 | 관측 | 저비용·고효과(리플렉션 제거) | 미수록(신규) |
| B-2 | GetTargeting | 관측 | 타겟팅 판정 자명화 | 미수록(신규) |
| C-1 | RunUntil 타겟팅 엣지 | 시점 | 타겟팅 순간 프리즈 | 미수록(신규) |
| C-2 | editorPaused 노출 | 진단 | 정지 원인 즉시 판별 | 미수록(신규) |
| D-* | 러너 문서/가드 | 문서 | 삽질 방지 | 문서 갱신 |

**최소 착수 세트**: 사용자 관점 타겟팅 QA를 정식화하려면 **A-1 + B-1** 두 개가 핵심. 나머지는 그 위에 얹는 편의.

---
---

# Task-7 추가 개선점 (라운드 진행 / 엑스트라 구성)

> 근거: [QA-시행착오.md](QA-시행착오.md) §Task-7. Task-5 의 "세팅 제어 + 관측 노출 부재" 패턴이 **라운드 진행 도메인**에서 반복됨 + **ScriptableObject 조작 안전** 이라는 새 축이 추가됨.

## 우선순위 A — 세팅 제어 (라운드/전장 구성)

### A-4. `SetBattlefieldExtra` — 엑스트라 구성 런타임 주입 ★최우선(활성 경로 재현의 열쇠)
- **무엇**: 현재 전장의 엑스트라 구성을 QA 로 켜고 파라미터를 세팅. `SetBattlefieldExtra(enabled:bool, baseDifficultyPercent?:number, difficultyGrowthPerRound?:number, useNormalRoundAsBase?:bool)` → `{ok:bool}`.
- **왜**: 엑스트라 활성 authored 전장이 없어도 **자동 연장·난이도 상승(DoD①③)** 을 정식 커맨드로 재현. 이번엔 `ExtraRounds`(SO) 필드를 리플렉션 없이 세팅했지만 **SO 영속 위험**(§D-4)을 러너가 직접 떠안았다. 커맨드가 내부에서 원복까지 책임지면 안전.
- **비고**: 커맨드가 **원본 스냅샷 → 세션 종료/Play 종료 시 자동 원복**을 보장하면 SO 오염 원천 차단.

### A-5. `ForceRound` / `SetRoundIndex` — 라운드 진행 강제
- **무엇**: `SetRoundIndex(index:int)` 로 정규/엑스트라 임의 회차로 점프, 또는 `ForceRound(phase:"End"|"Maintenance"|...)` 로 페이즈 강제.
- **왜**: "정규 마지막 클리어 순간", "엑스트라 서수 N" 을 결정적으로 만들어 종료↔연장 분기를 관측. 이번엔 `RoundIndex` 백킹필드 + `RequestStateChange` 를 리플렉션/직접 호출로 우회.

## 우선순위 B — 관측 노출

### B-3. `GetRoundState` — 라운드 진행 관측 ★저비용·고효과
- **무엇**: `{ roundIndex, phase, normalRoundCount, currentExtraOrdinal, extraEnabled, currentRoundSpawnSummary }`.
- **왜**: "지금 몇 라운드/어느 phase/정규냐 엑스트라 몇 회차냐/종료 vs 연장 어디로 갔나" 를 **한 관측으로**. 전부 `RoundManager` 에 이미 public 표면으로 있으니(RoundIndex·CurrentState·Battlefield.Rounds.Count·CurrentExtraOrdinal) **DTO 노출만** 하면 됨(게임 코드 변경 0).
- **이게 있었으면 라운드 상태 확인용 execute_code 리플렉션이 사라진다.**

### B-1(재확인). `GetUnitStats` — 침략자/유닛 스탯 드릴다운
- Task-5/18 에 이어 **또** 필요했음. 엑스트라 스폰 침략자의 `MaxHealth/Attack` 배수 적용을 보려면 스탯 관측이 필수인데 미구현이라, `UnitGenerator.GenerateAggressor` 리플렉션 스폰 + `StatSheet` 직접 읽기로 우회. **구현 우선순위 상향 근거 누적.**

## 우선순위 C — 시점 제어

### C-3. `RunUntil` 라운드 엣지 + async 결정 프리즈
- **무엇**: `roundCleared`, `extraEntered`, `battleEnded(win|lose)` 엣지 추가. 종료↔연장 **분기 직후**(BattleWin/Maintenance 확정 순간)에 프리즈.
- **왜**: 이번엔 분기가 `await UniTask.Delay(endPhaseDuration=3s)` 뒤라 one-shot execute_code 로 못 봐서 `endPhaseDuration` 을 리플렉션으로 줄이고 "무장→판독" 2호출로 쪼갬. 엣지 프리즈가 있으면 한 흐름에 관측 가능.

## 우선순위 D — 러너 경험(문서/가드)

### D-4. ScriptableObject 조작 안전 원칙 ★이번 최대 신규 리스크
- **무엇**: QA 가 SO(예: `BattlefieldData.ExtraRounds`) 필드를 조작할 때의 표준: ⓐ **SO 변경은 Play 종료로 리셋되지 않는다**(씬 오브젝트와 다름)는 경고. ⓑ 복구 목표를 "저장한 참조"가 아니라 **"알려진 원본 상수 상태"** 로 잡아 다중 호출/중간 실패에 강하게. ⓒ 가능하면 SO 직접 조작 대신 A-4 처럼 원복 책임지는 커맨드 사용.
- **왜**: SO 오염은 세션 밖으로 새어 다음 QA/플레이의 전제를 조용히 망가뜨린다(가장 위험한 조용한 실패).

### D-5. async 페이즈 전이를 execute_code 로 구동하는 패턴
- `endPhaseDuration`(등 지연) 리플렉션 축소 → `RequestStateChange`(public) 무장 → **다음 호출에서 판독**(툴 왕복이 지연보다 김). "무장/판독" 2호출 체이닝을 표준으로 문서화. 또는 A-5 `ForceRound` 로 대체.

---

## 요약 매트릭스 (Task-7 추가분)

| ID | 개선 | 유형 | 효과 | 상태 |
|----|------|------|------|------|
| A-4 | SetBattlefieldExtra (원복 책임) | 세팅 | 엑스트라 활성 경로(①③) 정식 재현 + SO 오염 차단 | 미수록(신규) |
| A-5 | ForceRound / SetRoundIndex | 세팅 | 종료↔연장 분기 결정적 재현 | 미수록(신규) |
| B-3 | GetRoundState | 관측 | 라운드 상태 리플렉션 제거(저비용·고효과) | 미수록(신규) |
| B-1 | GetUnitStats | 관측 | 침략자 스탯 배수 관측(Task-5/7/18 반복 요구) | 스펙 등재·미구현 |
| C-3 | RunUntil 라운드/분기 엣지 | 시점 | async 결정 순간 프리즈 | 미수록(신규) |
| D-4 | SO 조작 안전 원칙 | 문서 | 세션 밖 오염(조용한 실패) 방지 | 문서 갱신 |
| D-5 | async 전이 무장/판독 패턴 | 문서 | one-shot 한계 우회 표준화 | 문서 갱신 |

**이번 최소 착수 세트**: 엑스트라 라운드 QA 를 정식화하려면 **A-4 + B-3** 이 핵심(활성 구성 주입 + 라운드 상태 관측). **D-4**(SO 안전)는 구현 전이라도 러너가 당장 지켜야 할 가드.

---
---

# Task-11 추가 개선점 (임무 완수 신호 / 이벤트 관측)

> 근거: [QA-시행착오.md](QA-시행착오.md) §Task-11. 새 축: **소비자 없는(dangling) 이벤트의 발행 관측** + **음성 결과의 "미실행 vs 판정" 구분**(조용한 pause 재발).

## 우선순위 B — 관측 노출

### B-4. `GetLastEvents` / 이벤트 발행 관측 훅 ★신규(dangling 이벤트 검증의 열쇠)
- **무엇**: 최근 발행된 게임 이벤트(타입·페이로드·프레임)를 QA 로 조회. 예: `GetLastEvents(type?:string, sinceFrame?:int)` → `[{type, frame, payload}]`. 또는 특정 이벤트 1회 발행을 기다리는 `RunUntil` 엣지 `eventPublished(type)`.
- **왜**: `OnMissionCompletedEventDto` 처럼 **소비자가 0이고 상태 변화도 없는 신호**는 현재 어떤 관측 커맨드로도 "발행됐다"를 볼 수 없어, `GlobalEventBus`(static Handlers)에 QA 가 직접 구독을 걸어야 했다(+PlayerPrefs 크로스콜 싱크 + 리플렉션 정리). QA 계층이 이벤트 버스에 얇은 링 버퍼 하나를 두면 이 우회가 통째로 사라진다.
- **비고**: `GlobalEventBus` 에 QA 전용 tap(에디터 전용)만 붙이면 게임 코드 로직 변경 0. 발행 순서·페이로드까지 근거로 남길 수 있음.

### B-3(재확인). `GetRoundState`
- Task-7 에 이어 또 필요. 이번에도 `RoundIndex`/`CurrentState`/정규 라운드 수를 리플렉션으로 읽어 게이트(`RoundIndex==normalCount-1`)·분기(BattleWin vs Maintenance)를 판정. **누적 근거.**

## 우선순위 C — 시점 제어 & 진단

### C-2(재확인·승격). `editorPaused` 노출 ★조용한 pause 3번째 재발
- Task-5 에서 제기, Task-11 에서 **또** 발목. Play 는 켜졌는데 `EditorApplication.isPaused=true` 라 `UniTask.Delay`(async 전이)가 안 흘러, 음성 결과(발행 0·state 미전이)를 "정상 판정"으로 오독할 뻔했다.
- **개선**: ⓐ `GetBattleState`/`GetRoundState` 에 `editorPaused`·`frameCount` 를 항상 실어 async 판독의 유효성(실행됐는지)을 러너가 즉시 판별. ⓑ 나아가 QA 가 Play 를 켤 때 **isPaused 를 자동 해제**하거나, `Resume`/`SetTimeScale` 이 isPaused 도 함께 풀도록. **재발 빈도상 우선순위 상향.**

### C-4. async 판독의 "미실행 vs 판정" 가드
- **무엇**: RunUntil/Step 계열이 "조건 성립"과 "시뮬레이션 미진행"을 구분해 반환(예: `{satisfied, framesAdvanced}`). 
- **왜**: 음성 결과(이벤트 미발행 등)는 "코드가 그렇게 판정" 인지 "코드가 안 돎" 인지 구분이 필수. 이번엔 frameCount 로 수동 구분.

## 우선순위 D — 러너 경험(문서/가드)

### D-6. 음성 결과 검증 원칙 (신규)
- **무엇**: "기대가 '아무 일도 안 일어남'(이벤트 미발행·상태 불변)"인 스텝은, **실행이 실제로 일어났음을 먼저 입증**(frameCount 진행·async 완결)한 뒤에만 그 음성 결과를 유효로 인정. 
- **왜**: 이번 2b(엑스트라 중 미발행)가 조용한 pause 로 async 미실행이었는데 count=0 이 나와 "정상"으로 오독될 뻔함. 음성 결과는 "미실행"과 형태가 같아 가장 속기 쉽다.

### D-7. dangling 이벤트 구독 캡처 + 정리 패턴 (신규)
- static `GlobalEventBus.Handlers` 에 QA 캡처 핸들러 구독 시: ⓐ 사전에 기존 소비자 유무 확인(`hadExistingConsumer`) ⓑ 크로스콜 값은 PlayerPrefs 등 세션 싱크 ⓒ **끝에 반드시 리플렉션으로 Handlers 엔트리 원복/삭제**(Play 종료로 static 이 안 지워질 수 있음 — 누수 시 다음 QA 오염). B-4 훅이 생기면 불필요.

---

## 요약 매트릭스 (Task-11 추가분)

| ID | 개선 | 유형 | 효과 | 상태 |
|----|------|------|------|------|
| B-4 | GetLastEvents / 이벤트 발행 관측 훅 | 관측 | dangling 이벤트(임무완수 등) 발행 관측 정식화 | 미수록(신규) |
| C-2 | editorPaused/frameCount 노출 + isPaused 자동해제 | 진단 | 조용한 pause 오독 방지(3번째 재발, 승격) | 미수록(신규) |
| C-4 | async 미실행 vs 판정 구분 | 시점 | 음성 결과 유효성 자동 판별 | 미수록(신규) |
| D-6 | 음성 결과 검증 원칙 | 문서 | "미발행=미실행" 오독 방지 | 문서 갱신 |
| D-7 | dangling 이벤트 캡처/정리 패턴 | 문서 | 구독 누수(세션 오염) 방지 | 문서 갱신 |

**이번 최소 착수 세트**: 임무 완수처럼 소비자 없는 신호를 정식 검증하려면 **B-4**(이벤트 발행 관측 훅)가 핵심. **C-2**(editorPaused 노출)는 조용한 pause 가 3번째 재발한 만큼 실질 최우선 가드.

---
---

# Task-8 추가 개선점 (엑스트라 패배 규칙 / 경량 검증 사례)

> 근거: [QA-시행착오.md](QA-시행착오.md) §Task-8. 이번은 검증이 쉬웠던 사례라 신규 커맨드 요구는 적고, **누적 근거 강화 + 러너 판단 가이드**가 골자.

## 우선순위 B — 관측 노출

### B-3(재확인·누적). `GetRoundState`
- Task-7·11 에 이어 **세 번째**로 필요. 이번에도 `RoundIndex`/`CurrentState`/`RoundFailCount`/`RemainingFailCount`/`CurrentExtraOrdinal` 을 execute_code 로 직접 관측. 패배 규칙 검증엔 특히 `RemainingFailCount`(=UI 표기값)·`CurrentExtraOrdinal` 이 한 관측에 있으면 좋다.
- **누적 3회 → 실질 최우선 관측 커맨드로 굳음.** 필드가 전부 이미 public 이라 DTO 노출만.

### B-5. 상태 전이 강제/주입 관측용 경량 훅 (선택)
- **무엇**: `ForcePhase(phase)` + `PublishRoundEvent(type)`(에디터 전용) — QA 가 `_currentState` 리플렉션·이벤트 직접 발행으로 우회하는 걸 정식화.
- **왜**: 이번엔 `_currentState`(베이스 private) 리플렉션 + `GlobalEventBus.Publish(OnRoundLoseEventDto)` 로 패배 접수 분기를 고립 구동했다. 동기 전이라 안전했지만, notify-없는 상태 세팅/이벤트 주입은 러너가 매번 리플렉션으로 재발명한다. A-5(ForceRound)와 통합 가능.

## 우선순위 D — 러너 경험(문서/가드)

### D-8. "동기 vs async · 런타임 vs SO" 사전 판별 원칙 ★이번 핵심 교훈
- **무엇**: 검증 설계 전에 대상 코드에서 ⓐ 전이가 **동기**(`RequestStateChange` 직접)냐 **async**(`UniTask.Delay` 뒤)냐, ⓑ 판별 술어가 **런타임 상태**(RoundIndex 등)냐 **SO 데이터**(ExtraRounds 등)냐 를 먼저 읽는다.
- **왜**: 동기+런타임이면 **단일 execute_code 호출**로 이벤트 발행→즉시 관측이 가능해 무장/판독 2호출·조용한 pause·SO 오염 리스크가 전부 사라진다. 앞 작업이 async·SO 주입이었다고 관성으로 무겁게 끌고 오면 낭비. (Task-7/11 은 async+SO, Task-8 은 동기+런타임 — 같은 도메인이라도 검증 비용이 크게 다름.)

### D-9. notify-없는 상태 세팅 패턴
- `OnX` 가 `CurrentState==Y` 가드를 가질 때, `RequestStateChange(Y)` 는 리스너 부작용(스폰 등)을 부른다 → 베이스 `_currentState` 백킹필드를 리플렉션 세팅(notify 없이)해 **판정 대상 분기만 고립**. 베이스 private 은 `type.BaseType.GetField(...)` 로.

---

## 요약 매트릭스 (Task-8 추가분)

| ID | 개선 | 유형 | 효과 | 상태 |
|----|------|------|------|------|
| B-3 | GetRoundState (RemainingFailCount·ordinal 포함) | 관측 | 라운드/패배 상태 관측(3회 누적, 최우선화) | 미수록(신규) |
| B-5 | ForcePhase / PublishRoundEvent 경량 훅 | 세팅 | 상태·이벤트 주입 정식화(리플렉션 우회 제거) | 미수록(신규) |
| D-8 | 동기/async·런타임/SO 사전 판별 원칙 | 문서 | 검증 비용 오판(과무장) 방지 | 문서 갱신 |
| D-9 | notify-없는 상태 세팅 패턴 | 문서 | 리스너 부작용 없이 분기 고립 | 문서 갱신 |

**이번 교훈**: 같은 라운드 도메인이라도 **동기+런타임 판별**이면 검증이 훨씬 싸다(단일 호출). 러너는 앞 작업의 무거운 패턴(async 무장/판독·SO 주입)을 관성으로 끌고 오지 말고 **D-8 로 먼저 판별**할 것.

---
---

# Task-9 추가 개선점 (UI 동반 작업 / 버튼·다이얼로그 검증)

> 근거: [QA-시행착오.md](QA-시행착오.md) §Task-9. 새 축: **UI(씬 배선 의존) 검증** — 배선 확인·콜백 구동·부작용 없음의 근거화.

## 우선순위 A — 세팅/검증 지원

### A-6. UI 상호작용 QA 커맨드 (버튼 클릭/패널 상태) — 선택
- **무엇**: `ClickUiButton(name/path)` + `GetUiState(name)` → `{active, interactable}`. 또는 onClick 배선까지 검증하는 `InvokeButtonOnClick(name)`(등록된 onClick 리스너 실제 호출).
- **왜**: 이번엔 UI 매니저 public 콜백을 execute_code 로 직접 호출하고 GO `activeSelf` 를 리플렉션으로 읽었다. onClick "배선 자체"(버튼→콜백 연결)는 이 방법으로 못 본다. 실제 버튼의 등록된 onClick 을 호출·상태를 조회하는 커맨드가 있으면 배선까지 종단 검증되고 리플렉션도 준다.
- **비고**: 게임 코드 변경 0(에디터 전용 UI 탐색·이벤트 트리거).

## 우선순위 D — 러너 경험(문서/가드)

### D-10. UI 동반 작업: "씬 배선 먼저 확인" 원칙 ★
- **무엇**: 신규 UI(버튼/패널/매니저)를 동반한 작업 검증은 **로직보다 먼저** ⓐ 매니저 인스턴스가 씬에 존재하는지(`FindObjectsByType(..., FindObjectsInactive.Include, ...)`) ⓑ 직렬화 참조(버튼/패널 GO)가 null 아닌지 확인. 없으면 조용히 스킵 말고 "씬 배선 미완" 보고.
- **왜**: 배선은 인스펙터 작업이라 코드 리뷰·컴파일로 안 잡히고 Play 에서만 드러난다. 미배선이면 UI 레벨 DoD 는 라이브 검증 불가 — 사전 확인이 스킵/오판을 막는다.

### D-11. 거부/무전이 = 관측(부작용 0) + 근거 로그(fail-loud) 이중 확인
- **무엇**: "연타 거부"·"부적합 호출 거부"류는 ⓐ 부작용 없음(이벤트 카운트 불변·상태 불변) + ⓑ **거부 근거 로그**(`read_console{types:[error], filter_text}`)를 둘 다 확인. 
- **왜**: "안 일어남"만으론 "조용한 실패(미실행/버그로 인한 무반응)"와 구별 불가(§Task-11 D-6 의 UI 판). fail-loud 로그까지 봐야 "의도적 거부"로 확정.
- **비고**: `read_console` 의 `filter_text` 로 특정 로그를 집어내면 근거가 재현 로그에 명확히 남는다.

---

## 요약 매트릭스 (Task-9 추가분)

| ID | 개선 | 유형 | 효과 | 상태 |
|----|------|------|------|------|
| A-6 | ClickUiButton / GetUiState / InvokeButtonOnClick | 세팅·관측 | UI 버튼·onClick 배선 종단 검증(리플렉션 제거) | 미수록(신규) |
| D-10 | UI 동반 작업 씬 배선 먼저 확인 | 문서 | 미배선 오판/스킵 방지 | 문서 갱신 |
| D-11 | 거부/무전이 = 부작용0 + fail-loud 로그 이중 확인 | 문서 | 조용한 실패와 의도적 거부 구분 | 문서 갱신 |

**이번 교훈**: UI 동반 작업은 **씬 배선 확인(D-10)이 0순위**. 그 다음은 public 콜백 구동 + 실제 GO active 관측으로 충분(A-6 커맨드가 생기면 onClick 배선까지). 거부류는 **부작용 없음 + fail-loud 로그**를 함께 봐야 한다(D-11).

---
---

# Task-10 추가 개선점 (멤버 자원 충돌 / 씬 재로드 검증)

> 근거: [QA-시행착오.md](QA-시행착오.md) §Task-10. 새 축: **공유 Unity 에디터 동시 사용 충돌**(QA↔test) + **씬 재로드 리셋/NRE 검증**.

## 우선순위 E — 파티 오케스트레이션 (신규 카테고리) ★

### E-1. QA(라이브 Play)와 test(run_tests)의 에디터 Play 모드 상호배제
- **무엇**: 같은 Unity 에디터를 쓰는 QA 라이브 Play 세션과 test 의 run_tests(특히 PlayMode)는 **Play 모드라는 단일 자원을 경합**한다. 동시에 돌면 서로의 Play/씬을 리셋(frameCount 0·싱글톤 Instance null·연결 churn)해 검증이 깨진다.
- **개선안**:
  - (프로세스) 오케스트레이션이 **test 스테이지와 QA 스테이지를 동시 dispatch 하지 않기**(순차화). 최소한 "에디터 Play 점유" 를 잠그는 창구.
  - (도구) QA/test 진입 시 `set_active_instance` + "에디터 Play 사용 중" 락 표식(파일/상태) → 상대가 확인.
  - (러너 습관) 진입 즉시 `set_active_instance`, 이상 징후 시 `editor_state.tests`·`member-status` 로 타 멤버 점유 확인.
- **왜**: 이번에 test run_tests 가 내 QA Play 를 반복 리셋했고, 하마터면 그 부작용(SceneDataManager null·NRE)을 **정상 코드의 결함으로 오지적**할 뻔했다. 공유 자원 충돌은 오탐의 강력한 원천.

## 우선순위 D — 러너 경험(문서/가드)

### D-12. 갑작스런 리셋/null 은 "타 멤버 에디터 점유"부터 의심
- **무엇**: 성공하던 execute_code 가 frameCount 0·싱글톤 Instance null·Play 강제 종료를 보이면, **코드 결함으로 단정 전에** `editor_state.tests.last_run`·`member-status(test)` 로 다른 멤버의 run_tests/Play 점유를 확인.
- **왜**: 조용한 오판(정상 코드 오지적) 방지. 원인이 환경(공유 자원)일 때 코드로 쫓으면 시간 낭비 + 잘못된 지적.

### D-13. 씬 재로드 리셋 검증 = "주입한 비초기값이 지워졌나" (0 기대 금지)
- **무엇**: 재로드/재시작 리셋은 "값이 0인가"가 아니라 **재로드 전 주입한 비초기값이 사라지고 fresh-start 값이 됐는가**로 판정. 시작 로직이 값을 굴리는 시스템(예: RoundManager 는 시작 시 RoundIndex 0→1)에선 fresh 값이 0이 아니다.
- **왜**: 이번에 재로드 후 RoundIndex=1 을 "리셋 실패(0 기대)"로 오독할 뻔. 세팅한 2가 1로, fails 1이 0으로 바뀐 것(주입값 소멸)이 올바른 리셋 증거.

### D-14. 재로드/teardown 콘솔 판정: 인프라 로그 분리 + duplicate 로그의 정상/결함 구분
- **무엇**: ⓐ `read_console types=[error]` 결과에서 **MCP 브리지 인프라 로그(McpLog.cs 등, 파일 경로로 식별)를 걸러** 게임 NRE/Exception 만 판정. ⓑ 싱글톤 "duplicate detected/destroy" 로그는 **어느 매니저냐**로 판정: 교차씬 유지가 의도된 저장소(예: SceneDataManager=전장 보존)면 정상, 씬 한정이어야 할 전투 매니저면 결함(수명 정정 누락).
- **왜**: 재도전 NRE 0 확인 시 인프라 로그가 error 레벨로 섞였고, SceneDataManager duplicate 로그를 결함으로 오해할 소지가 있었다. 분리·구분 기준을 명시.

---

## 요약 매트릭스 (Task-10 추가분)

| ID | 개선 | 유형 | 효과 | 상태 |
|----|------|------|------|------|
| E-1 | QA↔test 에디터 Play 상호배제(순차화/락) | 오케스트레이션 | 공유 자원 충돌·오지적 방지 ★ | 프로세스/도구 |
| D-12 | 리셋/null 은 타 멤버 점유부터 의심 | 문서 | 환경 원인 오판 방지 | 문서 갱신 |
| D-13 | 리셋 판정 = 주입 비초기값 소멸(0 기대 금지) | 문서 | fresh-start≠0 오독 방지 | 문서 갱신 |
| D-14 | 콘솔: 인프라 로그 분리 + duplicate 정상/결함 구분 | 문서 | NRE 오탐/duplicate 오해 방지 | 문서 갱신 |

**이번 교훈**: 최대 리스크는 코드가 아니라 **공유 Unity 에디터 멤버 충돌(E-1)** 이었다. 라이브 QA 는 test 와 Play 모드를 경합하므로 순차화/코디네이션이 필요하고, 충돌 부작용(리셋·null·NRE)을 **코드 결함으로 오지적하지 않도록** 타 멤버 점유부터 확인(D-12)해야 한다.

---
---

# Task-12 추가 개선점 (데이터 출처 판정 / 조건부 표시 게이팅)

> 근거: [QA-시행착오.md](QA-시행착오.md) §Task-12. 새 축: **표시 데이터의 출처 판정**(스냅샷 vs 재조회) + **조건부 표시(게이팅)의 양방향 확증**. UI 정산 화면류에 재사용.

## 우선순위 D — 러너 경험(판정 기법)

### D-15. 조건부 표시(게이팅)는 off(숨김) + on(노출) 양방향 확증 ★
- **무엇**: "값 있을 때만 표시"류(HasFinalReward 게이팅, 미연동 자리 숨김 등)는 ⓐ 조건 false → 숨김뿐 아니라 ⓑ **조건 true → 노출+정확한 표기**까지 확인. 미연동 자리는 조립계층/DTO에 직접 값을 주입해 on을 시뮬레이션.
- **왜**: off(숨김)만 보면 "정상 게이팅으로 숨김"과 "코드 버그로 항상 안 뜨는 죽은 요소"를 **구별 불가**. 가짜값 금지(진실성)를 만족하는 듯 보여도 실제 연동 시 안 뜨면 결함. 이번 finalRewardRow: false 숨김 3건 + true 주입 노출 1건으로 진짜 게이팅 확정.
- **비고**: 순수 조립계층(Assembler)/DTO가 분리돼 있으면 뷰의 private 표시 메서드(ApplySettlementData)를 리플렉션 호출해 on 분기를 값 주입으로 직접 구동할 수 있다.

### D-16. 표시 데이터 출처(스냅샷 vs 실시간 재조회)는 소스와 구별되는 값으로 판정 ★
- **무엇**: 어떤 표시가 A(스냅샷/이벤트)에서 오는지 B(실시간 재조회/SO)에서 오는지 가릴 땐, **A와 B의 값이 우연히 같으면 구별 불가**. A에 소스(B)와 명확히 다른 고유값을 주입해, 표시가 A값이면 A 소비 확정.
- **왜**: 이번 기본보상 — 전장SO Reward가 0/0이라, 스냅샷을 0/0으로 발행했으면 재조회 버그가 있어도 0/0이 떠 통과로 오판했을 것. 스냅샷을 120/45로 발행 → 표시 120/45 → 전장SO(0/0)가 아니라 스냅샷 소비 확정. 소스값이 0 같은 흔한 값일 때 특히 위험.
- **비고**: 시나리오마다 값을 바꿔(120→200→60) 매번 fresh 소비도 확인 가능.

## 재확인 (기존 개선점이 예방으로 작동)

- **E-1(에디터 배타)**: 이번엔 진입 시 `member-status`로 test idle 확인 + 선제 코디네이션(run_tests 보류 요청)으로 **충돌 0**. Task-10에서 세운 프로세스가 사후 수습이 아니라 사전 예방으로 기능.
- **D-10(씬 배선 0순위)**: UI 작업 첫 스텝으로 직렬화 8필드 리플렉션 검사 → 8/8. NRE 결함 후보 선제 제거.
- **D-8(동기 관측)**: 펌핑 구조(TaskQueue 빈 큐→ShowPanel 동기) 코드 확인 후, 이벤트 한 발행으로 패널+텍스트+행 전부 한 호출 내 관측(async 불필요).
- **D-14(콘솔 출처 판정)**: 회귀로 의도 유발한 fail-loud LogError를 결함과 구별(정산 경로 error 0).

---

## 요약 매트릭스 (Task-12 추가분)

| ID | 개선 | 유형 | 효과 | 상태 |
|----|------|------|------|------|
| D-15 | 조건부 표시(게이팅) off+on 양방향 확증 | 문서 | 정상 게이팅 vs 죽은 요소 구별 ★ | 문서 갱신 |
| D-16 | 표시 출처(스냅샷 vs 재조회) 소스구별 값 주입 | 문서 | 우연 일치 오판 방지 ★ | 문서 갱신 |

**이번 교훈**: 정산 화면 같은 "표시" 작업의 검증 핵심은 **데이터 출처와 조건부 노출의 진위**다. ⓐ 값이 어디서 오는지는 소스와 구별되는 값으로 밝히고(D-16), ⓑ 조건부 표시는 숨김만이 아니라 노출까지 양방향으로 확증한다(D-15). 지난 태스크의 환경/배선 교훈(E-1·D-10)은 예방으로 자리잡아 이번엔 충돌·NRE 0.
