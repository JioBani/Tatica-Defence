# QA 시행착오 기록

> Task-5(최근접 타겟 우선순위) 라이브 QA를 수행하며 겪은 시행착오 정리.
> 목적: 다음 QA 러너가 같은 벽에 시간을 쓰지 않게 하고, QA 시스템 개선 근거(→ [QA-개선점.md](QA-개선점.md))로 삼는다.
> 작성: 2026-07-12 / 대상 작업: Task-5 (`Claude/develop/Task-5/`)

---

## 0. 한 줄 요약

원한 것은 **사용자 관점(블랙박스) QA**("석궁병이 눈으로 봐도 가장 가까운 적을 때리나")였으나, QA 계층이 **세팅 제어(적 스폰/위치)와 타겟 관측**을 둘 다 제공하지 않아, 결국 `execute_code` 리플렉션으로 실제 컴포넌트 메서드를 직접 구동하는 **화이트박스 통합 테스트**로 밀려났다. `execute_code`로 검증 자체는 성공(전 항목 PASS)했지만, 그건 "QA가 쉬워서"가 아니라 "정식 수단이 없어 우회한" 신호다.

---

## 1. 환경/도구 블로커 (검증 착수 이전)

### 1-1. QA 게이트웨이 도구(`qa_index`/`qa_call`/`qa_await`)가 세션에 아예 안 뜸
- **증상**: ToolSearch로 QA 게이트웨이 도구를 찾을 수 없음. `execute_code`(대체 경로)도 처음엔 없었음. 빌트인 Unity MCP 도구만 존재.
- **원인**: `~/.claude.json` 에 같은 프로젝트가 **경로 대소문자 차이**(`C:/Project/Tatica Defence` vs `c:/Project/Tatica Defence`)로 **두 스코프 이중 등록**되어 있었고, 각각 MCP 서버 버전이 **9.4.4 / 9.6.8** 로 어긋나 있었다. 활성 세션이 구버전(9.4.4) 서버에 붙었고, 구서버는 Unity가 `[McpForUnityTool]`로 등록한 커스텀 도구를 클라이언트로 실어주지 못했다(동적 도구 계층 부재 — `manage_tools` 메타툴도 없었음). Unity 패키지는 9.6.8.
- **조치**: 두 스코프의 서버 핀을 9.6.8로 통일(Unity 패키지와 일치) → **세션 재시작**(핀은 세션 시작 시 1회만 읽힘) → 9.6.8 서버 로드(`manage_tools`·`execute_code` 포함) → `manage_tools sync`(Unity 등록 상태 반영) → `qa_index/qa_call/qa_await` 노출 확인.
- **교훈**: QA 착수 전 **게이트웨이 도구 노출부터 확인**. 안 뜨면 코드가 아니라 MCP 서버 설정/버전을 먼저 의심. 설정 변경은 **세션 재시작**해야 반영된다(런타임 재연결로는 안 됨).

### 1-2. Play 진입을 "수동"으로 오해
- **증상**: 지시서/메모리에 "전장 진입·Play는 사람이 수동"이라 되어 있어, 처음엔 Play를 사용자에게 요청하려 함.
- **실제**: `manage_editor{action:play}` 로 MCP에서 직접 Play 진입 가능. (SceneData 셋업이 필요한 "전장 진입"만 수동일 수 있고, Play 토글 자체는 자동)
- **조치**: 지시서를 "Play는 MCP로 직접, SceneData 필요한 전장만 수동"으로 수정.
- **교훈**: "수동" 경계를 과대 해석하지 말 것. 되는지 한 번 눌러보고 판단.

### 1-3. 에디터가 조용히 pause 상태
- **증상**: `StartCombat` 후에도 phase가 `Ready`에서 안 넘어감. 시뮬레이션이 안 흐름.
- **원인**: `Time.timeScale=1`이었지만 **`EditorApplication.isPaused=true`** (에디터 레벨 일시정지). QA 상태(`GetBattleState`)엔 이 사실이 안 드러나서 한참 헤맴.
- **조치**: `execute_code`로 `isPaused` 진단 → `EditorApplication.isPaused=false`.
- **교훈**: 진행이 멈춰 보이면 `frameCount`/`isPaused`를 먼저 확인. → 개선점: **QA 상태에 `editorPaused` 노출 필요**.

---

## 2. 상황 세팅의 벽 (블랙박스 QA를 막은 핵심)

### 2-1. 적을 원하는 위치/타이밍에 못 놓는다
- DoD-S1("사거리 안 여럿 중 최근접")을 조직적으로 검증하려면 "적 2~3마리를 거리 3/1/2에, 먼 놈이 먼저 진입" 같은 구도가 필요.
- 그러나 `ForceSpawnAggressor`(적 강제 스폰)가 **미구현**. 침략자는 웨이브로 랜덤·자동 스폰되어 위치·타이밍 통제 불가 → **"여럿 동시 사거리" 순간을 만들 수단이 없음**.

### 2-2. 원하는 유닛을 못 얻는다
- `GiveUnit`/`ForceTerminalSlots` **미구현**. 상점에 뜬 후보로만 진행. 이번엔 슬롯0에 석궁병(원거리)이 우연히 있어 가능했음(운).

### 2-3. 전투가 빠르고, 원하는 순간에 못 멈춘다
- `RunUntil` 조건이 페이즈 전환·죽음 엣지뿐. "타겟이 바뀌는 순간", "N마리 사거리 진입" 같은 타겟팅 순간에는 프리즈할 수 없음.
- 진단하는 사이 전투가 **무인으로 ~26초 진행** → 웨이브가 거의 끝나 1마리만 남음(다수 침략자 관측 창을 놓침).

---

## 3. 관측의 벽 (화이트박스로 새게 만든 결정타)

- **`GetCombatState`에 타겟 링크가 없다.** 디펜더/침략자의 위치·체력·상태는 주지만 "이 디펜더가 **어느 적을** 겨누는가"가 없음.
- 즉 블랙박스로는 "석궁병이 뭘 때리는지"조차 알 수 없어, `Attacker.Victim`(코드상 **공개 프로퍼티인데도 DTO에 미노출**)을 리플렉션으로 읽어야 했다. → **화이트박스 전환의 결정적 이유.**

---

## 4. execute_code 사용 중 기술적 함정

- **`using` 지시문 금지**: 컴파일러가 `auto`→`codedom`(C# 6)로 떨어지면 메서드 본문에 `using` 지시문을 못 쓴다 → 전부 **완전수식명**(`UnityEngine.Object...`)으로 작성해야 함.
- **C# 6 제약**: 로컬 함수 금지 → `System.Func<>` 람다로 대체. 람다에서 mutable 캡처가 껄끄러워 `int[]` 홀더 사용.
- **진영 필터**: `OnTriggerEnter2D`가 같은 `fraction`이면 early-return. 후보를 유효 적으로 쓰려면 `Unit.fraction`을 Aggressor로 강제 후 복구해야 했음.
- **상태 세팅**: `ActionStateController.CurrentState`가 read-only → 백킹 필드 `_currentState`를 리플렉션으로 세팅해 "Downed" 재현.
- **`RunUntil` 타임아웃**: 호출 시점 이후 "새 엣지"만 반응하는데, 이미 지난 엣지를 기다려 transport 타임아웃 발생. → 상태를 먼저 동기 관측(`GetBattleState`)으로 확인하고 조건을 걸어야 함.
- **정리(cleanup) 원칙**: 실물 컴포넌트를 조작하므로 **원본 저장 → `try/finally`로 무조건 복구**(위치·fraction·상태·리스트·`_victim`·timeScale). 여러 execute_code로 쪼개면 중간 실패 시 복구가 안 되니 **한 호출에 try/finally로 묶음**.

---

## 5. 그래서 어떻게 검증했나 (최종 방식)

`Time.timeScale=0` 프리즈 상태에서 실제 `Attacker`의 진짜 메서드 경로를 제어 입력으로 구동(실제 Victim 3개를 거리 3/1/2 배치, 최근접이 목록 첫 번째가 아니게):
- A: `TryAcquireTarget` → 최근접 선정 (DoD-S1) — PASS
- B: `IStateListener.OnStateRun(Attack)` + 타겟 Downed → 다음 최근접 재타겟 (DoD-S2) — PASS
- C: `OnTriggerEnter2D`(보유 중 더 가까운 적 진입) → 비교체 가드 — PASS
- D: `OnTriggerExit2D`(타겟 이탈) → 남은 최근접 재선정 — PASS
- E: `OnTriggerEnter2D`(타겟 없을 때) → 최초 획득 배선 — PASS
- 보조: EditMode `NearestTargetSelectorTests` 7/7 PASS
- 조직적 확인: 실전투에서 석궁병이 침략자를 획득해 Attack 상태 전이 → 최초 획득 배선이 실동작함을 라이브로 확인.

산출물: `Claude/develop/Task-5/qa-실행로그.md`, `qa-integration-test.cs`, `qa-시나리오.md`.

**한계 명시**: 위 A~E는 물리 트리거·프레임 진행을 우회하고 private 메서드를 직접 부른 **화이트박스**다. "플레이어가 실제로 겪는 경로"의 종단 재현은 아니며, 그 이유는 §2·§3의 세팅·관측 부재다.

---
---

# Task-7 추가 기록 (정규·엑스트라 라운드 구성 / 자동 연장)

> 작성: 2026-07-12 / 대상 작업: Task-7 (`Claude/develop/Task-7/`)
> Task-5 와 같은 결(세팅·관측 부재 → `execute_code` 우회)이 **라운드 진행 도메인**에서 반복됨. 새로 드러난 함정(특히 ScriptableObject 영속) 위주로 기록.

## 0. 한 줄 요약

검증 대상은 "정규 클리어 후 엑스트라 자동 연장 / 비활성 즉시 종료 / 회차별 난이도 상승"이었다. **비활성 종료(DoD②)** 는 현행 전장이 마침 엑스트라 비활성이라 라이브로 바로 봤지만, **활성 경로(①③)** 는 ⓐ 엑스트라 활성 authored 전장도, ⓑ 엑스트라를 켜거나 라운드를 진행시킬 QA 커맨드도 없어서 `execute_code` 로 **런타임에 config 를 주입하고 상태머신을 직접 구동**했다. 검증은 전 항목 PASS 지만, 역시 "정식 수단이 없어 우회"한 신호.

## 1. 세팅의 벽 — 엑스트라 활성 상황을 만들 수단이 없다

- **엑스트라 활성 전장 부재**: 배치된 '개성 방어전'은 `ExtraRounds.enabled=false`, `baseRound.spawnEntries` 비어 있음(=엑스트라 미저작). 자동 연장·난이도 상승은 **활성 전장에서만** 발현하는데 그런 전장이 없음.
- **주입 커맨드 부재**: `qa-spec.json` 에 엑스트라 구성을 켜거나(SetBattlefieldExtra 류) 라운드 인덱스를 진행/강제(ForceRound 류)하는 커맨드가 전무. 관측계(GetBattleState 등)만 있음.
- **결과**: `RoundManager.Instance.Battlefield.ExtraRounds`(SO)를 리플렉션 없이 public 게터로 얻어 `enabled/baseRound/파라미터`를 런타임에 직접 세팅. 라운드 진행은 `RoundIndex` 백킹필드(`<RoundIndex>k__BackingField`)를 리플렉션으로 세팅해 정규/엑스트라 구간을 오갔다.

## 2. 관측의 벽 — 라운드 상태가 QA로 안 보인다

- `GetBattleState` 에 **RoundIndex·현재 phase·정규 라운드 수·CurrentExtraOrdinal·엑스트라 활성 여부·현재 라운드 구성**이 없다(또는 이번 시나리오에 필요한 만큼 없음). 전부 `RoundManager` public 표면을 `execute_code` 로 읽어 확인.
- 침략자 스탯 배수 적용 확인엔 스폰된 침략자의 `MaxHealth/Attack` 를 읽어야 하는데, `GetUnitStats` 가 **미구현**(Task-18에서도 지적). 그래서 `UnitGenerator.GenerateAggressor` 를 리플렉션으로 불러 실제 침략자를 스폰하고 `StatSheet` 를 직접 읽었다.

## 3. 이번에 새로 밟은 함정 — ScriptableObject 변경의 영속성 ★

- **증상 우려**: `ExtraRoundConfig` 는 `BattlefieldData`(ScriptableObject) 의 필드다. **Play 모드에서 SO 필드를 바꾸면 Play 종료 후에도 변경이 남는다**(씬 GameObject 와 달리 SO 는 Play 종료로 리셋되지 않음). 방치하면 다음 세션에 "엑스트라가 켜진 전장"이 오염된 채로 남는다.
- **조치**: 모든 SO 조작을 `try/finally` 로 **알려진 원본 상수**(`enabled=false, baseDifficultyPercent=0, difficultyGrowthPerRound=1.5, baseRound.spawnEntries` 비움)로 복구. 원본 "참조"를 저장하는 대신 **불변 원본 상태를 상수로** 되돌려, execute_code 호출이 쪼개져도(각 호출은 C# 변수 공유 X) 어느 호출에서든 동일하게 원복 가능하게 함.
- **교훈**: 조작 대상이 **SO 냐 씬 오브젝트냐**를 먼저 구분. 씬 런타임 상태(RoundIndex·serialized 필드 인스턴스·스폰 유닛)는 Play 종료로 리셋되지만 **SO 필드는 반드시 명시 복구**. 복구 목표를 "저장된 참조"가 아니라 "알려진 상수 상태"로 잡으면 다중 호출/중간 실패에 강하다.

## 4. 시점 제어의 벽 — async 전이 결정을 한 호출로 못 본다

- 종료↔연장 **분기**(`WaitAndTransitionToMaintenance`)는 `End` 진입 후 `await UniTask.Delay(endPhaseDuration)`(기본 3초) 뒤에 결정된다. `execute_code` 는 one-shot 동기라 그 async 완료를 한 호출에서 기다릴 수 없다.
- **조치**: ⓐ `endPhaseDuration` 을 리플렉션으로 0.05초로 축소 → ⓑ `RequestStateChange(End)`(public)로 무장(호출 1) → ⓒ 다음 execute_code 호출(툴 왕복 = 수 초 > 0.05초)에서 `CurrentState` 판독(호출 2). "무장 → 판독"을 **호출 2개로 분리**하고, 판독 호출에서 다음 케이스를 곧바로 무장하는 식으로 체이닝.
- `RunUntil` 로는 이 결정 엣지(BattleWin vs Maintenance)를 못 잡는다(페이즈 전환·죽음 엣지 위주 + "호출 이후 새 엣지만" 제약).

## 5. 그래서 어떻게 검증했나 (최종 방식)

실제 shipped 코드를 그대로 호출(리플렉션은 접근용, 로직 대체 아님):
- S-A: `ExtraRoundDifficultyScaler.GetDifficultyPercent` 직접 호출 — 복리 공식·단조·가속·계약 예외 (DoD③ 산식) PASS
- S-B: `RoundManager.GetCurrentRoundData`/`CurrentExtraOrdinal` 를 RoundIndex 세팅하며 호출 — 정규→엑스트라 라우팅·끝없이 baseRound·빈 데이터 예외 (DoD① 구성) PASS
- S-C: `UnitGenerator.GenerateAggressor` 로 실제 침략자 스폰 → private `ApplyExtraRoundDifficulty` 호출 — 서수0 ×1.3 / 서수2 ×5.2 / ramp / RecoverFullHealth / 정규 미적용 (DoD③ 적용) PASS
- S-D: 비활성 현행 전장 + 정규 마지막 → `RequestStateChange(End)` 라이브 구동 → **BattleWin** (DoD② 즉시 종료) PASS
- S-E: 활성 주입 + 정규 마지막 → 동일 구동 → **Maintenance(연장)** + RoundIndex 진입 + ordinal 0 (DoD① 자동 연장) PASS

**한계 명시**: "끝없는 연장"의 무한 실주행은 불가·불필요 → 라우팅 무종료(서수 0·2 baseRound 반환) + 활성 시 분기가 Maintenance(연장) 반환을 확인해 대체. 활성 경로는 런타임 주입이라 **"코드 동작 성립"** 검증이며, 특정 전장 에셋에 엑스트라를 실제로 켠 인게임 종단은 데이터 저작(사용자)의 몫으로 main 에 보고.

---
---

# Task-11 추가 기록 (임무 완수 판정 / 엑스트라 연장 신호)

> 작성: 2026-07-12 / 대상 작업: Task-11 (`Claude/develop/Task-11/`)
> Task-7 의 라운드 진행 도메인 위에서, **"소비자 없는 이벤트(dangling)의 발행 관측"** 이라는 새 관측 벽과 **조용한 pause 재발(Task-5 §1-3)** 이 겹친 사례.

## 0. 한 줄 요약

검증 대상은 "정규 소진 순간 임무 완수(승리 확정) **1회** 신호 + 확정 보상 스냅샷 / 발행 후 비활성 종료·활성 연장 / 잘못된 구성 fail-loud". 핵심 신호 `OnMissionCompletedEventDto` 는 **설계상 소비자가 0(dangling)** 이라 QA 커맨드로 발행을 볼 방법이 없어 `GlobalEventBus` 에 구독을 걸어 캡처했고, 게이트(정규 마지막 정확 일치) 1회성은 라이브 async(End→전이)를 구동해 확인했다. 전 항목 PASS.

## 1. 관측의 벽 — 소비자 없는 이벤트의 발행을 어떻게 보나

- 임무 완수는 **비-종료 신호 이벤트**(struct, 보상 스냅샷)로만 표현되고 **소비자가 없다**(설계상 dangling — 보상 실지급은 범위 밖). 상태 변화·UI 없음 → `GetBattleState` 등 어떤 관측 커맨드로도 "발행됐다"를 볼 수 없다.
- **보완**: `GlobalEventBus`(static `Handlers` dict)에 캡처 핸들러를 **구독**해 발행을 가로챘다. 발행 내용(마나·경험치 스냅샷)은 핸들러가 받은 이벤트에서 직접 읽음.
- **발행 내용 검증**: 실제 private `PublishMissionCompleted()` 를 반사 호출 → 스냅샷이 `Battlefield.Reward` 값을 그대로 싣는지(mana777/exp88 세팅→777/88), 발행 후 원본을 999로 바꿔도 이미 발행된 값 불변인지(struct 값 복사) 확인.

## 2. 크로스콜 캡처 — execute_code 가 쪼개져도 발행을 세는 법

- 발행은 라이브 async(`End` 진입 + `endPhaseDuration` 지연 후) 안에서 일어나 **무장/판독이 2호출로 갈린다**. 그런데 구독 핸들러가 캡처한 값은 execute_code 호출이 끝나면 사라진다(호출 간 C# 변수 공유 X).
- **해법**: 핸들러가 발행 시 **`PlayerPrefs`(크로스콜 싱크)** 에 count·mana 를 기록 → 다음 호출에서 `PlayerPrefs.GetInt` 로 판독. 구독 자체는 static `Handlers` 가 delegate 를 붙들어 호출 간 유지됨.
- **정리(누수 방지)**: static `Handlers` 는 Play 종료로도 안 지워질 수 있어(도메인 리로드 전까지), 끝에 **리플렉션으로 `Handlers` 엔트리를 삭제**(설계상 다른 소비자 0 이라 통째 제거해도 안전 — 사전에 `hadExistingConsumer=false` 확인) + `PlayerPrefs.DeleteKey`.

## 3. 조용한 pause 재발 ★ (Task-5 §1-3 이 또)

- **증상**: 2b(엑스트라 중 미발행) 무장 후 판독하니 `CurrentState` 가 여전히 `End`, 발행 count=0. 처음엔 "미발행 정상"으로 오독할 뻔했으나 **state 가 안 넘어간 게 이상** → 진단.
- **원인**: `EditorApplication.isPaused=True`(frameCount=2). Play 는 켜졌지만 에디터가 조용히 일시정지라 `UniTask.Delay` 가 안 흘러 async 전이가 아예 미실행. 그 상태의 count=0 은 "발행 안 됨"이 아니라 **"판정 자체가 미실행"** 인 무효값.
- **함정의 교훈**: async 판독에서 **기대값(count=0/state=X)이 나와도, 그게 "코드가 그렇게 판정" 인지 "코드가 아직 안 돎" 인지 구분해야 한다.** 음성 결과(발행 없음)일수록 `frameCount`/`isPaused` 로 **실행이 실제 일어났는지** 먼저 확인. 이번엔 unpause(→frameCount 진행) 후 2b 를 재구동해 정상 완결(count=0 + Maintenance)로 다시 받았다.
- (부수) pause 중 2b async 는 이어진 2c 재무장(`RequestStateChange(End)`)이 `_endPhaseCts` 를 취소해 완전히 폐기됨 → 2b 초회는 이중으로 무효였다.

## 4. 그래서 어떻게 검증했나 (최종 방식)

- S-1(동기): `PublishMissionCompleted` 반사 호출 → 발행 1회 + 보상 스냅샷 충실도·불변성 (DoD① 발행) PASS
- S-2(동기): SO `reward=null` → InvalidOperationException·미발행 / SO `rounds=[]` → `StartRound` InvalidOperationException (DoD③ fail-loud) PASS
- S-3(라이브 async, 무장/판독): 게이트가 **정규 마지막 정확 일치**에서만 발행 —
  - 2a(경계+비활성): 발행 1 + `BattleWin`(종료)
  - 2c(경계+활성): 발행 1 + `Maintenance`(비-종료 연장) + RoundIndex 엑스트라 진입
  - 2b(엑스트라 서수0+활성): 발행 **0**(재발행 없음) + `Maintenance`
  → DoD①(정규 소진 시 1회, 엑스트라 중 미발행) + DoD②(비활성 종료/활성 연장) PASS

**한계 명시**: 발행 관측은 소비자 부재로 구독 캡처, 활성 경로는 런타임 config 주입(Task-7 과 동일 성격). 코드 동작 성립 검증이며, 특정 전장에 엑스트라를 실제 켠 인게임 종단은 데이터 저작 몫.

---
---

# Task-8 추가 기록 (엑스트라 라운드 패배 규칙)

> 작성: 2026-07-12 / 대상 작업: Task-8 (`Claude/develop/Task-8/`)
> Task-7/11 의 라운드 도메인 3연속. 이번엔 **검증이 오히려 쉬웠던 사례** — "왜 쉬웠나"를 남겨 다음 러너가 불필요하게 async·SO 주입으로 무겁게 가지 않도록.

## 0. 한 줄 요약

"엑스트라 구간 잔여 패배 0 / 엑스트라 첫 패배 즉시 전장 종료(승리 정산) / 정규 패배 불변" 을 검증. 변경 지점(`RemainingFailCount`·`OnRoundLose`)이 **동기 전이**라, Task-7/11 을 괴롭힌 async(무장/판독 2호출·조용한 pause)·SO 주입(엑스트라 config)이 **둘 다 불필요**했다. 단일 execute_code 호출에서 이벤트 발행 → 즉시 종단 관측. 전 항목 PASS.

## 1. 왜 이번엔 async 도, SO 주입도 필요 없었나 (판단 포인트)

- **동기 전이**: `OnRoundLose` 는 `OnRoundLoseEventDto` 구독 핸들러이고, 그 안에서 `RequestStateChange(BattleWin|RoundLose)` 를 **동기 호출**한다. `WaitAndTransition*`(UniTask.Delay)류 async 를 타지 않는다. → `GlobalEventBus.Publish(new OnRoundLoseEventDto())` 한 방으로 전이가 그 자리에서 끝나, 같은 호출에서 `CurrentState` 를 바로 읽으면 된다. (Task-7/11 은 종료·연장·임무완수가 `End` 진입 후 `endPhaseDuration` 지연 뒤라 async 였다.)
- **판별 술어가 `RoundIndex` 만**: 두 규칙 모두 `CurrentExtraOrdinal>=0`(= `RoundIndex >= Rounds.Count`)으로 갈린다. `extra.enabled` 를 보지 않는다. → 엑스트라 구간 재현에 **SO(ExtraRounds) 주입이 불필요**, `RoundIndex` 백킹필드만 세팅. SO 오염 리스크(§Task-7 D-4) 자체가 없음.
- **교훈**: 검증 설계 전, 대상 전이가 **동기냐 async 냐** / 판별 술어가 **런타임 상태냐 SO 데이터냐** 를 먼저 코드에서 확인하라. 동기+런타임이면 단일 호출 화이트박스가 가장 싸고 안전하다. 앞선 작업이 async 였다고 관성으로 무장/판독·SO 주입을 끌고 오지 말 것.

## 2. 부작용 없는 상태 세팅 — notify 없이 `_currentState` 주입

- `OnRoundLose` 는 `CurrentState==Combat` 일 때만 작동. Combat 을 만들려고 `RequestStateChange(Combat)` 를 쓰면 리스너(RoundAggressorManager)가 스폰을 시작하는 등 **부작용**이 인다.
- **조치**: `StateBaseController` 베이스의 private `_currentState` 백킹필드를 리플렉션으로 직접 세팅(= notify 없이 상태만). 그러면 `OnRoundLose` 의 `CurrentState==Combat` 체크는 통과하되 진입 리스너는 안 깨움. 판정 대상(패배 접수 분기)만 고립해서 구동.
- 주의: 베이스 클래스 private 필드는 `typeof(RoundManager).GetField` 로 안 잡힘 → `rmt.BaseType.GetField("_currentState", NonPublic|Instance)`.

## 3. 사소한 함정 — 이벤트 네임스페이스

- `OnBattleWinEventDto` 를 `Scenes.Battle.Feature.Events` 로 넣어 컴파일 실패("type ... does not exist"). 실제는 `Scenes.Battle.Feature.Events.RoundEvents`(OnRoundLose/OnMissionCompleted 와 동일 폴더/NS). 완전수식명 쓸 땐 NS 를 grep 으로 확정하고 넣을 것.

## 4. 그래서 어떻게 검증했나 (최종 방식)

- S-1(단일 호출): `RoundIndex`·`RoundFailCount.Value` 세팅하며 `RemainingFailCount` 판독 — 엑스트라는 누적 무관 0, 정규는 Max−fails (DoD①) PASS
- S-2(단일 호출, `OnBattleWinEventDto` 구독 캡처):
  - 2-extra: `_currentState=Combat` + 엑스트라서수0 + `Publish(OnRoundLoseEventDto)` → `BattleWin` + RoundFailCount 미증가 + OnBattleWin 발행 (DoD② 즉시 종료·실패 아님) PASS
  - 2-normal(회귀): 정규 + 동일 → `RoundLose` + 패배 증가 (DoD③ 정규 불변) PASS
  - 2-guard: Maintenance + 동일 → 전이 없음 (Combat 한정 가드 불변)

**한계 명시**: "즉시 전장 종료" 후 실제 정산(보상 배수·화면)은 SubFeature-28 범위 → 승리 정산 종료 상태(`BattleWin`) 전이 + 정산 신호(`OnBattleWinEventDto`) 발행까지 확인. RoundFailCount 미증가로 "RoundLose 경로를 건너뜀(=실패 아님)" 을 입증.

---
---

# Task-9 추가 기록 (엑스트라 클리어 확정 후 퇴장 조작 — UI 포함)

> 작성: 2026-07-12 / 대상 작업: Task-9 (`Claude/develop/Task-9/`)
> 라운드 도메인 4연속. 처음으로 **UI(버튼·다이얼로그) 레벨까지 종단 검증**한 사례. "UI 가 씬에 배선됐는가"를 먼저 확인하는 게 관건이었고, 다행히 배선돼 있어 UI 콜백까지 라이브로 봤다.

## 0. 한 줄 요약

"엑스트라 진행 중에만 뜨는 '클리어 확정 후 퇴장' 버튼 → 확인 다이얼로그 → 확인 시 승리 종료(연타 거부) / 취소 무전이 / 정규 회귀 없음" 을 검증. 신규 `ClearAndExitUiManager` 가 **씬에 실제 배선**(버튼·다이얼로그 GO 연결)돼 있어, 매니저 public 콜백(onClick 대상)을 직접 구동해 UI 노출·전이를 종단 관측. 전이가 동기(Task-8 과 동일 성격)라 SO 주입·async 없이 단일 호출로 끝났다. 전 항목 PASS.

## 1. 첫 관문 — "UI 가 씬에 배선됐는가"부터 확인

- 설계가 명시: 버튼/다이얼로그 오브젝트 배치와 onClick 연결은 **인스펙터 작업**이라 코드만으로 완결 안 됨. → UI 매니저가 씬에 없거나 참조가 비었으면 UI 레벨(①②④) 라이브 검증이 불가하고 **보고 대상**이 된다.
- **첫 스텝을 UI 존재·배선 확인으로**: `FindObjectsByType<ClearAndExitUiManager>(FindObjectsInactive.Include, ...)` 로 인스턴스 수 확인 + 직렬화 참조(`exitButtonRoot`·`confirmDialogPanel`)를 리플렉션으로 읽어 null 아님·GO 이름 확인. 이번엔 1개·연결됨(ClearExitButton/ClearExitConfirmPanel) → 진행. (없었으면 impl/main 에 "씬 배선 미완" 보고하고 UI 검증 스킵 명시할 참이었다.)
- **교훈**: 신규 UI 를 동반한 작업은 **로직 검증 전에 씬 배선부터 확인**. 배선은 코드 리뷰로 안 잡히고 Play 에서만 드러난다. 없으면 조용히 넘기지 말고 보고.

## 2. UI 레벨 검증 방법 — 픽셀 클릭 대신 콜백 직접 구동

- 실제 버튼 픽셀 클릭·마우스 이벤트는 QA 로 재현이 번거롭다. 대신 **onClick 이 부르도록 설계된 public 콜백**(`OnClickClearAndExit`/`OnClickConfirmExit`/`OnClickCancelExit`)을 직접 호출하고, 관측은 **실제 UI 상태**(`exitButtonRoot.activeSelf`·`confirmDialogPanel.activeSelf`)로 했다.
- 버튼 노출 바인딩(DoD①)은 `IsExtraRoundActive.Value`(RxValue) 를 올렸다 내렸다 하며 `exitButtonRoot.activeSelf` 가 따라오는지로 확인 — UI 매니저의 OnChange 구독이 실제로 작동함을 입증.
- **한계 명시**: onClick "배선 자체"(버튼→콜백 연결)는 이 방법으로는 못 본다(인스펙터/스크린샷 영역). 콜백 동작·컴포넌트 참조까지가 코드 QA 범위. 보고에 이 경계를 적었다.

## 3. 연타/부적합 호출 = fail-loud 인지 콘솔로 확증

- "연타 거부"·"비-엑스트라에서 인텐트 호출 거부"는 **관측 가능한 부작용이 '아무 일 없음'** 이라, §Task-11 D-6(음성 결과 함정)과 같은 위험이 있다. 그래서 두 축으로 입증:
  - 관측: `OnBattleWinEventDto` 발행 카운트가 안 늘어남(중복 승리 차단) + `CurrentState` 불변.
  - fail-loud: `read_console{types:[error], filter_text:"클리어 확정 후 퇴장"}` 로 `Debug.LogError` 3건(연타 2·비-엑스트라 1) 실재 확인 → "조용히 거부" 가 아니라 "로그로 드러내며 거부".
- **교훈**: 거부/무전이 검증은 "안 일어났다"만으론 부족 — **거부의 근거 로그(fail-loud)까지 확인**해야 "조용한 실패"와 구분된다. read_console 의 `filter_text` 로 특정 로그를 집어내면 근거가 명확.

## 4. 그래서 어떻게 검증했나 (최종 방식)

- S-1: `IncrementRoundIndex` 진입 감지 + `exitButtonRoot.activeSelf` 바인딩 (DoD① 노출/숨김) PASS
- S-2(단일 호출, UI 콜백 구동 + OnBattleWin 캡처): ② 클릭→다이얼로그 / ④ 취소→닫힘·무전이 / ③ 확인→BattleWin+정산신호+버튼숨김 / ③ 연타→중복 승리 0 / 가드 비-엑스트라→오종료 차단 (DoD②③④⑤) PASS
- S-3: read_console 로 fail-loud LogError 3건 확증 PASS

**한계 명시**: UI 매니저 public 콜백 직접 구동(실제 픽셀 클릭·onClick 배선은 인스펙터·수동). 승리 종료 후 정산은 SF-28 범위 → 종료 상태 전이 + 정산 신호까지 확인.

---
---

# Task-10 추가 기록 (정규 패배 임계·재도전 씬 재로드 — 멤버 충돌·재로드 검증)

> 작성: 2026-07-12 / 대상 작업: Task-10 (`Claude/develop/Task-10/`)
> 라운드 도메인 5연속. 이번의 두 큰 벽: ⓐ **공유 Unity 에디터를 test 멤버와 동시 사용해 충돌** ⓑ **씬 재로드 경로 검증(리셋·NRE·싱글톤 수명)**. 둘 다 앞 태스크엔 없던 새 유형.

## 0. 한 줄 요약

"정규 패배 3회에 임무 실패 종료 / 종료 화면 재도전·로비 / 재도전=전투 씬 재로드로 처음부터" 를 검증. 최대 난관은 **환경**이었다 — `test` 멤버가 같은 Unity 에디터에서 run_tests(PlayMode)를 돌려 내 QA Play 세션이 반복적으로 리셋됐다. 원인 특정 후 test 와 코디네이션해 해소하고, 재도전 씬 재로드의 리셋·NRE 0·싱글톤 수명 정정을 종단 확인. 전 항목 PASS.

## 1. 최대 벽 — 공유 Unity 에디터 멤버 충돌 ★

- **증상**: Play 진입이 6초+ 지연·transition 에 갇힘, execute_code 가 "Timeout"→"No Unity Editor instances found", 그리고 성공하던 호출이 갑자기 **frameCount 0** 반환 + `SceneDataManager.Instance=null` + `RoundManager.Battlefield` NRE.
- **오해 위험**: 처음엔 이 NRE·null 을 **Task-10 코드 결함(SceneDataManager 씬 수명 오정정)** 으로 의심했다. 하지만 임의 판단하지 않고 진단하니 —
- **진짜 원인**: `editor_state` 의 `tests.last_run` 에 방금 테스트 실행 흔적. `member-status` 로 `test` 멤버 확인 → **test 가 같은 에디터에서 run_tests(PlayMode)를 돌려** Play 모드를 점유·씬 재로드·도메인 churn 시킨 것. 내 QA Play 와 test 의 run_tests 가 **하나의 에디터 Play 모드를 동시 경합**. frameCount 0·SceneDataManager 초기화·연결 churn 전부 이걸로 설명됨.
- **조치**: ⓐ `set_active_instance` 로 인스턴스 고정("No Unity Editor instances found" 해소). ⓑ `test` 에게 직접 send — "내 QA(라이브 Play) 끝날 때까지 run_tests 보류" 코디네이션 요청. ⓒ 종료 후 test 에 "재개해도 됨" 신호. ⓓ main 에도 환경 이슈로 보고(동시 dispatch 회피 제안).
- **교훈**:
  - **QA(라이브 Play)와 test(run_tests)는 같은 에디터의 Play 모드라는 단일 자원을 두고 경합**한다. 동시에 돌면 서로를 리셋한다.
  - 갑작스런 frameCount 0·싱글톤 Instance null·Play 강제 종료가 보이면, **코드 결함으로 단정 말고** `editor_state.tests`·`member-status` 로 **다른 멤버의 에디터 점유부터 의심**. (조용한 오판 방지 — 하마터면 정상 코드를 결함으로 지적할 뻔.)
  - 해소는 **멤버 간 직접 코디네이션**(공유 자원 잠금 프로토콜). 진입 전 set_active_instance 로 인스턴스 고정.

## 2. 씬 재로드 검증 — "리셋됐다"의 기준값 함정

- 재도전은 `LoadScene("Battle")` 로 전투 씬을 재로드해 리셋한다. 검증하려 재도전 전 `RoundIndex=2`·`RoundFailCount=1`(비초기값) 세팅 → 재로드 후 값 확인.
- **함정**: 재로드 후 `RoundIndex=1` 이 나와 "리셋 실패(0 기대)"로 오독할 뻔. 실제로 **1이 이 프로젝트의 정상 fresh-start 값** — 새 `RoundManager` 의 `Start→StartRound→StartStateBase(Maintenance)→OnStateEnter(Maintenance)→IncrementRoundIndex(0→1)`. (앞 태스크들 초기 스냅샷도 전부 RoundIndex=1 이었음 — 이걸 기억해 오독을 막음.)
- **입증 논리**: 내가 세팅한 값은 RoundIndex=2·fails=1 인데, 재로드 후 RoundIndex=1(2 아님)·fails=0(1 아님) → **세팅값이 아니라 fresh 값** → 재로드가 상태를 처음으로 되돌림. "기대 0"이 아니라 "**내가 넣은 비초기값이 사라졌는가**"가 올바른 리셋 판정 기준.
- **교훈**: 리셋 검증은 "0 이 나오는가"가 아니라 "**주입한 비초기값이 지워졌는가**"로 본다. 시작 로직이 값을 굴리는 시스템(여기선 라운드 인덱스 +1)에선 fresh 값이 0이 아닐 수 있다.

## 3. 씬 재로드 NRE 0 + 싱글톤 수명 정정 확인

- main 강조: 재도전 재로드 경로 **콘솔 NRE 0**. `read_console clear` → 재로드 → `read_console types=[error]`.
- **결과 해석 주의**: error 레벨에 MCP 브리지 인프라 로그(`McpLog.cs` "Client handler exited")가 섞임 → **게임 코드 error 와 인프라 로그를 구분**(파일 경로 `Library/PackageCache/...unity-mcp`)해서 "게임 NRE 0" 판정.
- **"duplicate detected" 는 결함 아님**: "SceneDataManager duplicate detected. Destroying SceneDataManager." 가 Warning/Log 로 뜸. 이건 설계 의도 — SceneDataManager 는 전장 보존 위해 **교차씬 유지(예외)** 라, 재로드된 씬의 새 인스턴스가 기존(영속) 인스턴스를 감지해 자기 파괴 → 그래서 `bfInstanceID` 보존. **다른 전투 싱글톤의 duplicate 로그가 없다는 것 자체가** 그들이 씬 한정으로 정정돼(리셋) 재로드 시 중복이 안 생긴다는 증거.
- **교훈**: 재로드/teardown 검증에선 ⓐ error 레벨에서 **인프라 로그를 걸러** 게임 NRE 만 본다, ⓑ 싱글톤 "duplicate/destroy" 로그는 **어느 매니저냐**로 정상(교차씬 유지 예외)/결함(리셋돼야 할 게 안 됨)을 가른다.

## 4. 그래서 어떻게 검증했나 (최종 방식)

- S-1: MaxFailCount=3 + IsMissionFailed 경계 + 3회째 종단 구동(→BattleLose) (DoD①) PASS
- S-2: 종료 패널 하위 Button onClick 지속호출 = 재도전/로비 콜백 (DoD②) PASS
- S-3: 비초기값 세팅→OnRetryButtonClick 재로드→fresh 리셋+전장 보존(bfID)+싱글톤 중복 0+게임 NRE 0 (DoD③) PASS
- S-4: OnLobbyButtonClick→activeScene=BattleFront+selectedBattlefield null (DoD④) PASS
- S-5: 엑스트라 잔여 0·엑스트라 패배/퇴장→BattleWin (DoD⑤ 회귀) PASS

---
---

# Task-12 추가 기록 (정산 화면 — 스냅샷 소비·값 게이팅 검증)

> 작성: 2026-07-12 / 대상 작업: Task-12 (`Claude/develop/Task-12/`)
> 성격: UI 정산 화면(BattleWinUiManager 확장 + BattleSettlementData/Assembler 신규). 클린 통과(지적 0)였으나, 이번에 **두 개의 새 판정 기법**을 세웠다: ⓐ 스냅샷 소비 vs 실시간 재조회 구별, ⓑ 조건부 표시(게이팅)의 양방향 확증.

## 0. 한 줄 요약

"엑스트라 퇴장/패배→BattleWin→정산 표시, 전투정보·보상 게이팅(HasFinalReward), 확인→로비"를 라이브 종단 검증. 배선 8/8·NRE 0·전 DoD PASS. 지난 태스크 교훈(E-1 코디네이션, D-10 배선 0순위)이 그대로 작동해 환경 충돌 0. 새로 얻은 것은 **데이터 출처 판정법**.

## 1. 스냅샷 소비 vs 실시간 재조회 — 소스와 구별되는 값 주입 ★

- **상황**: 기본 보상 표시(baseRewardText)가 ⓐ 임무완수 시점 `OnMissionCompletedEventDto` 스냅샷(`_confirmedReward`)을 소비하는지, ⓑ 승리 종료 시점에 `Battlefield.Reward`를 재조회하는지 — 코드는 스냅샷 소비(설계 DD-1: 이벤트 체이닝 억제)지만, **관측만으로 이 둘을 구별**해야 진짜 검증.
- **함정**: 현재 전장 '개성 방어전'의 SO `Reward`가 **mana=0/exp=0**. 만약 내가 스냅샷을 0/0으로 발행했다면, 재조회 버그가 있어도 0/0이 떠서 **통과로 오판**했을 것.
- **기법**: 스냅샷을 **소스(전장SO 0/0)와 명확히 구별되는 고유값**(120/45, 200/80, 60/15)으로 발행. 표시가 120/45로 뜨면 → 전장SO(0/0)가 아니라 스냅샷을 소비한 것이 확정. 시나리오마다 값을 바꿔(120→200→60) 매번 fresh 스냅샷을 소비함도 확인.
- **교훈**: "이 표시가 A에서 오나 B에서 오나"를 가릴 땐, **A와 B의 값이 우연히 같으면 구별 불가**. 반드시 소스별로 구별되는 값을 주입해야 한다. 소스값(전장SO)이 0 같은 흔한 값일 때 특히 위험.

## 2. 조건부 표시(게이팅)는 양방향으로 — off 숨김만으론 "죽은 행"과 구별 불가 ★

- **상황**: 배수·최종 보상 행(finalRewardRow)은 SF-29 미연동(`finalReward=null`)이라 HasFinalReward=false → 숨김이 기대. 시나리오 A/B/C 전부 `finalRewardRow.active=False`.
- **함정**: **숨김(false)만 확인하면** "게이팅이 작동해 숨김"인지 "그 행이 애초에 영구히 안 뜨는 죽은 요소(코드 버그로 항상 false)"인지 **구별 불가**. 가짜값 금지(DoD③)를 만족하는 것처럼 보여도, 실제 SF-29 연동 시 안 뜨면 그건 결함.
- **기법**: 반대편을 강제로 만들어 노출까지 확인. `BattleSettlementAssembler.Assemble(..., ExtraFinalReward(2.5,500,200))`로 HasFinalReward=true DTO를 만들어 `ApplySettlementData`(리플렉션) 호출 → `finalRewardRow.active=True` + '×2.5'/'마나500·경험치200' 표기 확인. 이로써 A/B/C의 숨김은 **진짜 게이팅**(조건 false라 숨김, 조건 true면 노출)임이 확정.
- **교훈**: 조건부 표시/활성 검증은 **off(숨김)와 on(노출) 양쪽**을 봐야 완결. off만 보면 정상 게이팅과 dead element를 구분 못 한다. SF-29 같은 미연동 자리를 시뮬레이션(조립계층에 직접 값 주입)해 on을 만들 수 있다.

## 3. 재확인된 것 (지난 교훈이 작동)

- **동기 관측 경로(D-8)**: `TaskQueue.Enqueue`가 빈 큐면 `ShowPanel()`(패널 SetActive)을 동기 실행하고 `ApplySettlementData`(텍스트·행)도 `OnBattleWin` 내 동기 → `OnBattleWinEventDto` **한 발행으로 패널+텍스트+행 전부 한 호출 내 관측**. async arm/read 불필요. (펌핑 구조를 코드로 먼저 확인하고 경로 선택.)
- **씬 배선 0순위(D-10)**: 구동 전 직렬화 8필드 리플렉션 검사 → 8/8 할당 확인해 NRE 결함 후보 선제 제거. UI 작업의 첫 스텝.
- **에디터 배타 접근(E-1)**: 진입 시 `member-status`로 test idle 확인 + 진입 즉시 test에 "run_tests 보류" 선제 코디네이션 → 충돌 0. Task-10에서 세운 프로세스가 이번엔 사전 예방으로 작동.
- **fail-loud 로그 구별(D-14)**: 회귀 테스트로 비-엑스트라 ConfirmExit를 의도 유발 → error 레벨 LogError가 떴지만 **내가 유발한 설계된 방어 로그**로 식별(정산 표시 경로 A~E는 error 0). error 레벨 로그가 곧 결함이 아님을 출처로 판정.

## 4. 그래서 어떻게 검증했나

- S-A: 엑스트라 퇴장(ConfirmExtraClearAndExit)→BattleWin+정산 패널+전투정보+스냅샷(120/45)+행 숨김 (DoD①②③) PASS
- S-B: 엑스트라 패배(OnRoundLose)→BattleWin+정산(200/80) (DoD①) PASS
- S-C: 비-엑스트라 승리→extraOrdinalRow 숨김(60/15) (DoD⑤·②③) PASS
- S-D: HasFinalReward=true 주입→finalRewardRow 노출+배수/최종 표기 (DoD③ 게이팅 반대편) PASS
- S-E: OnConfirmButtonClick→ClearAll(null)+BattleFront (DoD④) PASS
- S-F: MaxFailCount=3·엑스트라 잔여0·정규 임계·ConfirmExit 거부 (DoD⑥ 회귀) PASS
