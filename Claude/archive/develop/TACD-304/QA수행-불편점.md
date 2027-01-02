# QA 자동화 — 수행 중 불편했던 점 (라이브 실측 회고)

> 작성: `qa-scenario` 멤버 · 2026-06-07
> 출처: S1 라이브 스모크 + GetCombatState.aggressors[] 스폰 검증 + 자동화 시연 시도
> 대상 독자: `define`(요구사항·우선순위 재검토) · `impl`(구현 보강)
> 성격: 실제로 qa_index/qa_call 만으로 전장을 QA 하면서 **직접 부딪힌** 마찰 기록. 추측 아님.

---

## 0. 맥락 — 이 회고가 나온 작업

- 전장에 플레이모드로 진입해 **qa_index 로 커맨드 발견 → qa_call 로만** 소환·배치·전투시작·관측 수행(게임 소스 0줄 안 봄).
- 1라운드 해피패스 스모크(소환→배치→전투→관측), 전투 중 침략자 스폰 관측, (2성 합성→클리어) 자동화 시연 착수.
- 그 과정에서 아래 마찰들을 겪음.

> **균형 참고(잘 된 점):** qa_index(압축 목록)+qa_call 디스패치는 매끄러웠고, 반환이 qa-spec.json 과 잘 맞았으며(봉투 일관·NRE 0), "코드 몰라도 QA"(D-5)는 실제로 성립했다. 아래는 그걸 전제로 한 **개선 포인트**다.

---

## 1. 우선순위 요약 (체감 강도 순)

| # | 불편 | 강도 | 한 줄 |
|---|------|------|-------|
| P1 | **시간을 통제 못 함** | ★★★ | 세상이 발밑에서 바뀌고, 전투가 폴링보다 빨라 관측 불가 |
| P2 | **변화 감지가 맹목 폴링뿐** | ★★★ | "Combat 되면/전투 끝나면 알려줘"가 없어 창을 계속 놓침 |
| P3 | **제어·셋업 커맨드 미구현** | ★★★ | Reroll·GiveUnit 등 S2/S3 미구현 → 결정적 상황 구성 불가 |
| P4 | **환경 보장이 수동(사람/impl)** | ★★ | 일시정지·비포커스 비틱을 사람이 풀어줘야 함 (UR-1 자율성 구멍) |
| P5 | **입력 결과가 boolean뿐** | ★★ | 거부돼도 "왜"(마나·상한·풀)를 모름 |
| P6 | **인스턴스 조작마다 선행 관측** | ★ | id 캐오려고 매번 관측 1왕복 |
| P7 | **스크린샷 반환값이 거짓말** | ★ | path 주는데 파일은 아직(또는 영영) 없음 |
| P8 | **"한눈에 전체" 스냅샷 없음** | ★ | 정비 한 컷 보려고 4번 나눠 호출 |
| P9 | **"받아짐 vs 효과남" 분리** | ★ | StartCombat→Ready, 전이 타이밍이 안 보여 멈춘 줄 |

---

## 2. 상세

### P1. 시간을 내가 통제 못 한다 — 세상이 발밑에서 바뀜 ★★★
- **증상**: 게임 시간이 계속·빠르게 흘러, 관측→판단→입력 하는 사이에 상태가 변한다. 전투는 폴링 간격보다 빨리 끝난다.
- **실제 사례**:
  - 의도와 무관하게 `livesLeft` 2→1→0 으로 떨어지고 라운드가 자동 재도전되다 BattleLose 로 종료됨. 내가 "관측한 상태"가 다음 커맨드 칠 땐 옛 상태(TOCTOU).
  - 첫 스모크에서 `GetCombatState.aggressors[]` 가 채워진 프레임을 **한 번도 못 잡음**(매 샘플 빈 배열). 전투가 있었음은 스샷의 "처치 140" 으로 사후 확인.
- **영향**: 전투 페이즈 QA 가 "찍어서 운으로 관측"이 된다. 단계별 검증 불가.
- **개선 제안**: **시간 제어를 1급 QA 셋업 커맨드로.** `Pause()`/`Resume()`/`Step(frames)`/`SetTimeScale(x)`. (요구사항 §5에서 '시간 제어 후순위'로 둔 것을 **전투 QA 를 위해 재검토** 권장.) — 실제로 impl 이 슬로모(timeScale=0.2)를 런타임 주입해주자 침략자 스폰을 여유 있게 캐치했다 = 시간 제어의 필요성 실증.

### P2. 변화 감지가 맹목 폴링뿐 ★★★
- **증상**: 특정 상태(예: phase=Combat, 전투 종료, 침략자 스폰)가 되길 기다리려면 `GetCombatState`/`GetBattleState` 를 **계속 다시 부르는 것 말고 방법이 없다.**
- **실제 사례**: `StartCombat` 후 Ready→Combat 전이를 기다리며 여러 번 헛폴링. 슬로모 전엔 스폰 창을 계속 놓침.
- **영향**: 호출·토큰 낭비 + 그래도 놓침.
- **개선 제안**: **조건 대기(블로킹) 프리미티브.** `WaitForPhase(phase, timeoutMs)` / `WaitForCombatEnd(timeoutMs)` 처럼 "그 상태가 될 때까지 블록하고 스냅샷 반환". (도구가 자동 루프를 도는 게 아니라 *단발 대기* — D-1 의 '판단·반복은 에이전트' 와 충돌하지 않음. 폴링을 도구 안으로 한 번 접는 것뿐.)

### P3. 제어·셋업 커맨드가 미구현이라 결정적 상황을 못 만든다 ★★★
- **증상**: qa_index 목록엔 있으나 호출하면 미구현 에러. 랜덤·운에 의존하는 상황을 강제로 만들 수 없다.
- **실제 사례**: 자동화 시연 "리롤해서 2성 만들기"를 위해 `Reroll` 호출 →
  `"커맨드 'Reroll' 구현(QaApi 메서드)이 없습니다. 드리프트 검증기를 확인하세요."` (S2). 셋업 대안 `GiveUnit`(S3)도 미구현 추정.
- **영향**: "특정 소환수 강제 등장 / 동일 3개로 2성 합성 / 특정 적 스폰" 같은 **UR-3(셋업/주입)** 시나리오를 못 돌린다. 정상 플레이로만 상황을 만들어야 해 느리고 비결정적.
- **개선 제안**: 시연·합성/시너지 QA 에 필요한 **셋업 커맨드 우선 구현**(GiveUnit·ForceTerminalSlots), 제어 보강(Reroll·IncreasePlacementLimit·MoveUnit). 더해서 **qa_index 가 '미구현'을 표시**해주면(스펙엔 있는데 호출하면 에러 = 발견과 실제가 어긋남) 에이전트가 헛호출을 피한다.

### P4. 환경 보장이 수동(사람/impl) ★★
- **증상**: 플레이모드가 **일시정지** 상태이거나 에디터 **비포커스라 틱이 멈춰**, 시간 기반 진행이 전부 정지. QA 가 스스로 풀 수 없다.
- **실제 사례**: StartCombat 후 phase 가 `Ready` 에 고정·스폰 0·스샷 미flush. 원인=isPaused=True. impl 이 `EditorApplication.isPaused=false`+`Application.runInBackground=true` 를 execute_code 로 주입해줘서야 풀림.
- **영향**: "사람 개입 없는 자동 QA"(UR-1·§1 동기)의 정면 구멍. 매 세션 사람/impl 의 execute_code 가 필요.
- **개선 제안**: **환경 보장을 QA 셋업 커맨드로 1급화** — `EnsureRunnable()`(unpause + runInBackground + timeScale 보장)을 스모크 진입 전 한 번 호출. (P1 의 시간 제어와 한 묶음.)

### P5. 입력 결과가 boolean 한 글자 — "왜 거부됐는지"가 없다 ★★
- **증상**: `SummonUnit→{summoned:bool}`, `PlaceUnit→{placed:bool}`, `StartCombat→{started:bool}`. false 면 이유가 없다.
- **영향**: QA 의 핵심이 "실패 진단"인데, 거부 사유(마나 부족? 벤치 풀? 배치상한 초과? 빈 칸 아님?)를 알려면 `read_console` 로 LogWarning 을 따로 긁어 상관관계를 맞춰야 한다(컨벤션 4-5 는 LogWarning 을 남기지만 봉투엔 안 옴).
- **개선 제안**: 거부 시 봉투에 **사유 코드/메시지** 포함. 예: `{placed:false, reason:"PLACEMENT_LIMIT_REACHED"}`. (조용한 실패 금지 원칙을 **반환에도** 반영.)

### P6. 인스턴스 조작마다 선행 관측으로 id 를 캐와야 한다 ★
- **증상**: `PlaceUnit`/`SellUnit`/`MoveUnit` 은 `instanceId` 가 필요 → 먼저 `GetBenchState`/`GetGridState` 로 id 를 얻는 1왕복이 강제된다.
- **실제 사례**: 소환 직후 바로 배치하려 해도 `GetBenchState` 로 `-35508` 류 id 를 캐온 뒤에야 PlaceUnit 가능.
- **영향**: D-3+D-4 짝 설계 의도는 이해하나, 유닛이 늘면 "id 조회→입력" 왕복이 누적(왕복·토큰).
- **개선 제안**: 보조 식별 허용 — `SummonUnit` 가 **소환된 instanceId 를 반환**(현재 {summoned:bool}만), 또는 "방금 소환한 것"/슬롯·종류 기준 지정.

### P7. 스크린샷 반환값이 거짓말한다 ★
- **증상**: `Screenshot` 이 **path 를 먼저 반환하는데 실제 PNG 는 아직 안 써져 있다.** Glob 로 파일 존재를 따로 확인해야 했고, 정지 상태에선 영영 안 생겼다.
- **영향**: 반환 path 가 "파일 준비됨"을 보장하지 못해, 바로 이미지를 열면 없다.
- **개선 제안**: flush 완료 후 반환하거나 `{path, written:true}` 로 기록 완료를 신호.

### P8. "한눈에 전체" 스냅샷이 없다 ★
- **증상**: 전장 한 컷을 보려 `GetBattleState`+`GetGridState`+`GetBenchState`+`GetTerminalState` 를 따로따로(각 왕복).
- **영향**: PR-1(작게)과의 트레이드오프는 알지만, 정비 한 컷에 4호출.
- **개선 제안**: 옵션형 합본 스냅샷(`GetSnapshot(scope)`)을 두되 **기본은 분할 유지**(토큰). 필요 시 한 번에.

### P9. "받아짐"과 "효과남"이 분리돼 전이 타이밍이 안 보인다 ★
- **증상**: `StartCombat→{started:true}` 인데 phase 는 즉시 Combat 이 아니라 `Ready`. 입력은 먹었지만 상태 전이는 나중.
- **실제 사례**: Ready 에서 멈춘 줄 알고 한참 헤맴(실은 시간 정지 + 전이 대기였음 — P1·P4 와 얽힘).
- **개선 제안**: 커맨드가 다음 전이 힌트를 주거나(`{started:true, nextPhase:"Ready→Combat"}`), P2 의 `WaitForPhase` 로 흡수.

---

## 3. 요구사항 추적 (어디에 닿나)

- **P1·P2·P4** → UR-1(사람 없는 자동 QA)·§5(시간 제어 후순위) **재검토**. 전투 페이즈 QA 의 전제 조건.
- **P3** → UR-3(셋업/주입) 구현 진척 + qa_index 의 미구현 표시.
- **P5·P7·P9** → 컨벤션 4-5(조용한 실패 금지)를 **반환 봉투/비동기 결과에도** 적용.
- **P6·P8** → PR-1 과의 균형 안에서 왕복 절감(반환에 id 포함 / 옵션 합본).

---

## 4. 한 줄 결론

**P1(시간 제어) + P2(조건 대기) + P3(셋업/제어 구현)** 이 없으면 전투·합성·시너지 등 "시간이 흐르거나 상황을 만들어야 하는" QA 는 사실상 불가능에 가깝다. 관측·스펙 정합·D-5(코드 무지 QA) 같은 토대는 이미 좋으니, **다음 보강 우선순위는 '시간·대기·셋업' 세 축**으로 모인다.

---

## 추가 회고 (2026-06-23 · SubFeature-1 능력치 QA · `team/qa` 멤버)

> 출처: 능력치 10종 단일화/단위·범위 QA(스탯 패널 관측 + 실전투 단일채널 검증)를 qa_call + execute_code + AssetDatabase 로 수행하며 부딪힌 실측.

### 해소 확인 (이전 P-항목 대비)
- **P1(시간 제어) 해소됨**: `Pause`/`Resume`/`Step`/`SetTimeScale` 가 구현되어 사용 가능. `Step`/`RunUntil` 은 `[blocking]` → **`qa_call` 아니라 `qa_await`** 로 호출해야 한다(qa_call 은 거부).
- **README 의 "전장 진입·Play 는 사람이 수동" 은 더 이상 사실 아님**: `manage_editor{action:"play"}` 로 플레이모드 진입하면 전장이 정상 초기화된다(round 1·mana 1000·터미널 4슬롯 자동 채움). 프론트엔드 경유 불필요. README §5 문구 갱신 권장.

### 새로 부딪힌 마찰 (다른 세션 참고용)
- **G1. `EditorApplication.isPaused` 가 play 재시작 후에도 잔존 ★★★(시간 함정)**: 이전 세션에서 QA `Pause`/`Step` 을 쓰면 에디터 일시정지 토글이 켜지는데, **stop→play 로 플레이모드를 재시작해도 이 플래그가 풀리지 않는다.** 그 상태에선 `SetTimeScale(2)` 를 줘도 `Time.timeScale=2` 이지만 에디터 pause 가 위에서 시뮬을 멈춰, 전투를 시작해도 침략자 스폰·이동이 0 으로 멈춰 보인다(겉보기 "전투가 안 됨"). **진단**: `execute_code` 로 `EditorApplication.isPaused` 확인. **해제**: `EditorApplication.isPaused=false`. → impl 에 제안: QA `Resume`/`SetTimeScale` 가 게임 pause 뿐 아니라 `EditorApplication.isPaused` 도 함께 내리도록(혹은 P4 의 `EnsureRunnable` 에 포함).
- **G2. 전투 가속은 최대 2배까지만 안전**: `SetTimeScale(6)` 등 고배속은 오류/불안정 유발(사용자 경고·실측). 전투 관측은 `SetTimeScale(2)` 가 상한. 더 잘게 보려면 `Step` 으로 프레임 전진.
- **G3. 스탯 패널을 프로그램으로 띄우면 화면 밖에 위치**: QA 에 유닛 선택/패널 열기 커맨드가 없어 `StatInfoPanel.Show(unit)` 를 execute_code 로 직접 호출했는데, `PositionAt` 가 `anchoredPosition` 을 화면 밖(수만 단위)으로 잡아 `Screenshot` 에 안 잡힌다. **우회**: RectTransform 의 anchor/pivot 을 (0.5,0.5), anchoredPosition 을 (0,0) 으로 직접 재설정 후 촬영. 더 정확히는 셀 텍스트(`StatCell` 의 TMP_Text)를 직접 덤프하는 게 스샷보다 신뢰적. → 제안: `SelectUnit(instanceId)`(실입력=OnObjectSelectedEvent 발행) 커맨드가 있으면 패널 QA 가 깔끔.
- **G4. `execute_code` 는 기본 C# 6(CodeDom)**: 상단 `using` 지시문 불가(메서드 본문으로 컴파일됨) → **정규화 이름 사용**(`UnityEngine.Object.FindAnyObjectByType<...>()`). 그냥 `Object` 는 `object`/`UnityEngine.Object` 로 모호. 타입 못 찾으면 `unity_reflect{action:search}` 로 정확한 네임스페이스 확인(예: `RoundManager` → `Scenes.Battle.Feature.Rounds`).
- **G5. 단위테스트 불가 항목엔 AssetDatabase 직접 검증이 강력**: 직렬화 마이그레이션(`FormerlySerializedAs` 물리값 계승) 검증은 플레이모드 불필요 — `AssetDatabase.LoadAssetAtPath` 로 SO 를 역직렬화해 값을 읽고, baseline 은 `git show <SHA>:<path>` 로 대조하면 된다. 작업 트리 `.asset` 이 아직 옛 키(`physicalAttack:`)를 보유한 상태가 오히려 마이그레이션을 진짜로 검증하는 상황.

### 전투 QA 셋업 팁 (실측)
- **수비 배치는 가운데 레인(인덱스 1·3, 1-based "2·4")에**: 침략자가 특정 레인(관측상 인덱스 2·3)에서 스폰·직진하는데, 수비를 레인 0 에 두면 **교전 없이 통과**해 목숨만 깎인다(공격 경로 미행사). 가운데 레인에 두면 원거리 사거리(예 궁수 5)가 전 레인을 커버해 항상 교전이 일어난다 = 단일채널 전투 시연 가능.
- **드릴다운/치트 여전히 [미구현]**: `GetUnitStats`·`GiveUnit`·`ForceTerminalSlots` 미구현 → 유닛별 상세 스탯은 `execute_code`(라이브 `UnitStatSheet.Get(kind).CurrentValue`)로, 자산값은 `AssetDatabase` 로 보강.
