# Task-9 — 코드 탐색 결과 (코드 모드): 전장 UI 구조 매핑

> 이 문서는 **구현 멤버(impl)** 의 위임 요청에 대한 코드 탐색 응답이며, 도메인 언어로 먼저 답한 뒤 필요한 경우 코드 단계까지 풀어낸 결과입니다.

## 요청 컨텍스트

- **요청자**: 구현 멤버(impl)
- **요청 단계**: DD(상세 설계) 작성
- **요청 내용**: 엑스트라 라운드 중 '클리어 확정 후 퇴장' 버튼 + '전장을 클리어하고 퇴장하시겠습니까?' 확인 다이얼로그 + 확인 시 전장 종료(승리) 전이 설계. 조사 4항목: ①전장 버튼 배선 패턴(Ready 버튼 등) ②재사용 확인 다이얼로그 유무 ③페이즈/라운드 UI 관측 수단 ④전장 종료(승리) 공개 진입점.
- **탐색 범위**: `Assets/Scenes/Battle/Feature/Ui/**`(AlertManager·ButtonHandler·RoundInfos/*·Market/*·SynergyInfo/*·StatInfoPanel/*), `Round/RoundManager.cs`·`RoundInfoViewer.cs`, `Common/Scripts/StateBase/StateBaseController.cs`, `Events/RoundEvents/OnMissionCompletedEventDto.cs`, grep(`SetReady`, `Confirm|Dialog|Modal|Popup`).

> **워킹트리 최신 상태 확인**: Task-7·Task-11이 이미 `RoundManager`에 반영돼 있음(`ExtraRoundConfig Battlefield.ExtraRounds`, `CurrentExtraOrdinal`, `PublishMissionCompleted`, 엑스트라 연장/패배 분기 존재). Task-9는 이 코드 위에서 설계하면 됨.

---

## ⚠️ 4항목 핵심 결론 (먼저 읽을 것)

1. **버튼 배선**: 두 패턴 공존 — (a) **인스펙터 UnityEvent 직결**(`Button.onClick`에서 `RoundManager.SetReady()` 같은 public 메서드를 씬에서 직접 지정. Ready 버튼이 이 방식으로 추정 — SetReady를 호출하는 C# UI 코드가 없음), (b) **핸들러 MonoBehaviour 메서드**(`ButtonHandler.OnClickShowEnemySideButton()` 처럼 MonoBehaviour의 public 메서드를 onClick에 연결).
2. **확인 다이얼로그**: **재사용 가능한 예/아니오 모달 없음.** `AlertManager`는 `Debug.Log`만 하는 스텁(실 UI 아님). → 신규 구현 필요. 참고할 기존 "패널+버튼" 패턴 = `BattleWinUiManager`(SetActive + DOTween + `UniTaskCompletionSource`로 확인 클릭 await + `GlobalTaskQueue(BattleUi)` 직렬화).
3. **페이즈/라운드 관측**: UI는 `IStateListener<PhaseType>` 구현 + `RoundManager.Instance.RegisterListener(this)` 로 페이즈 전이를 구독(`OnStateEnter/Exit`). **페이즈용 GlobalEventBus DTO는 없음.** 폴링 가능한 public: `CurrentState`, `RoundIndex`, **`CurrentExtraOrdinal`(≥0 이면 엑스트라)**. RxValue: `RoundFailCount`.
4. **전장 종료(승리) 공개 진입점**: **있음.** `RoundManager.RequestStateChange(PhaseType)` 가 **public**(StateBaseController, "외부에서 호출 가능"). → UI에서 `RoundManager.Instance.RequestStateChange(PhaseType.BattleWin)` 로 승리 종료를 직접 유발 가능. 별도 전용 래퍼(예: `SetReady`)는 승리용으론 없음.

---

## 응답

### 질문 1 — 전장 화면 버튼 배선 패턴

**도메인 표현**: 전장 UI 버튼은 두 방식으로 배선된다. 대부분 **씬 인스펙터에서 `Button.onClick`에 대상 컴포넌트의 public 메서드를 직접 연결**하고, 일부는 **얇은 핸들러 MonoBehaviour**의 메서드를 연결한다. 별도의 중앙 버튼 라우터/커맨드 시스템은 없다.

**코드 구조**:

- **`Assets/Scenes/Battle/Feature/Ui/` 하위 개괄**:
  - `AlertManager.cs` (스텁), `ButtonHandler.cs`(카메라 이동 핸들러), `SwitchViewManager.cs`
  - `RoundInfos/`: `RoundUiManager`(페이즈 문구 패널), `RoundFailCountUiManager`(남은 패배 표기), `BattleWinUiManager`/`BattleLoseUiManager`(종료 패널)
  - `Market/`: `MarketUiManager`, `ShopUiEventHandler`, `DefenderSlot`, `StarRatesPanel`, `DefenderPlacementLimitText`
  - `SynergyInfo/`: `SynergyInfoPanel`·`SynergyListPanel`·`SynergyDetailPanel`·`SynergyIndicator(Service)` 등
  - `StatInfoPanel/`: `StatInfoPanel`(유닛 선택 스탯 패널)·`StatCell`
- **Ready(전투 준비) 버튼 → `RoundManager.SetReady()`**:
  - `SetReady()` 는 `RoundManager`의 public 메서드 (`RoundManager.cs:271-277`): `if (CurrentState == Maintenance) RequestStateChange(Ready)`.
  - grep 결과 **`SetReady()` 를 호출하는 C# UI 코드가 없음**(호출처: `RoundManager` 정의, `QaApi`, `QaConditionFactory` = QA 자동화뿐). → **Ready 버튼 `onClick` 은 씬 인스펙터의 `UnityEvent`로 `RoundManager.SetReady`에 직접 바인딩**된 것으로 판단(코드 미경유). 이것이 "공개 메서드 직결" 패턴의 대표 사례.
- **핸들러 MonoBehaviour 패턴**: `ButtonHandler.OnClickShowEnemySideButton()` (`ButtonHandler.cs:8-13`) — 카메라 Y 이동(DOTween). onClick에 이 메서드를 연결하는 방식.
- **결론**: '클리어 확정 후 퇴장' 버튼도 **(a) 인스펙터 onClick → 전용 매니저 MonoBehaviour의 public 메서드** 로 붙이는 게 기존 관행에 부합(예: 신규 `ExtraExitUiManager.OnClickExit()`).

### 질문 2 — 확인(예/아니오) 다이얼로그

**도메인 표현**: **재사용 가능한 확인 모달/다이얼로그 컴포넌트가 없다.** 유일하게 이름이 비슷한 `AlertManager`는 실제 UI를 띄우지 않고 콘솔 로그만 남기는 스텁이다. 확인 다이얼로그는 신규로 만들어야 하며, 기존 "패널 표시 + 버튼 콜백" 패턴을 그대로 본뜨면 된다.

**코드 구조**:

- **`AlertManager`** (`AlertManager.cs:8-14`): `SceneSingleton<AlertManager>`, `public void Alert(string message) => Debug.Log(message)`. **실 다이얼로그 아님(스텁).**
- grep `Confirm|Dialog|Modal|Popup` 결과: 코드 심볼로서의 확인 모달 컴포넌트 **없음**(히트는 주석의 "확인", QA, SerializableDictionary 등 무관). 예/아니오 콜백을 받는 공용 팝업 부재.
- **참고할 기존 패턴 — `BattleWinUiManager`** (`BattleWinUiManager.cs`):
  - 패널 표시: `battleWinPanel.SetActive(true)` + `transform.DOScale(...).SetEase(Ease.OutBack)` (`:51-57`).
  - **확인 클릭 await**: `UniTaskCompletionSource _confirmClickSource`; `OnConfirmButtonClick()`에서 `_confirmClickSource.TrySetResult()` (`:18,45-47,62-68`).
  - **직렬화**: `GlobalTaskQueue.Enqueue(TaskQueueChannel.BattleUi, new QueuedTask(async () => { ...; await _confirmClickSource.Task; }))` (`:43-49`) — 여러 배틀 UI가 겹치지 않게 큐로 순차 표시.
  - 확인 버튼은 인스펙터 onClick → `OnConfirmButtonClick()` 연결(코드 미경유).
- `RoundUiManager`(`RoundUiManager.cs`)도 같은 SetActive+DOTween+GlobalTaskQueue 패턴(문구 패널). → **예/아니오 2버튼 확인 모달**은 이 골격에 취소 버튼/콜백 하나 더 얹어 신규 작성.

### 질문 3 — 라운드/페이즈 상태의 UI 관측 수단

**도메인 표현**: UI는 페이즈 전이를 **리스너 등록(옵서버 패턴)** 으로 구독한다 — `IStateListener<PhaseType>`를 구현하고 `RoundManager`에 자신을 등록하면 페이즈 진입/실행/이탈 콜백을 받는다. "지금 엑스트라인가"는 `RoundManager.CurrentExtraOrdinal` 폴링으로 안다. 페이즈용 전역 이벤트(GlobalEventBus)는 없다.

**코드 구조**:

- **페이즈 구독(주 패턴)**: `class XxxUiManager : MonoBehaviour, IStateListener<PhaseType>` + `RoundManager.Instance.RegisterListener(this)`(Awake) / `UnregisterListener`(OnDestroy). 콜백 `OnStateEnter/OnStateRun/OnStateExit(PhaseType)`.
  - 사례: `RoundUiManager`(`:14,26,41-85` — 페이즈별 문구 패널), `RoundInfoViewer`(`:13,38,41-59` — Maintenance에 프리뷰), `RoundAggressorManager`(전투 스폰).
  - 리스너 알림 메커니즘: `StateBaseController.NotifyEnter/Run/Exit`(`StateBaseController.cs:87-109`), 등록 API `RegisterListener/UnregisterListener`(`:114-131`).
- **폴링 가능한 public 관측점(RoundManager)**:
  - `PhaseType CurrentState` (`StateBaseController.cs:37`)
  - `int RoundIndex` (`RoundManager.cs:22`, get; private set)
  - **`int CurrentExtraOrdinal`** (`RoundManager.cs:261-269`): 엑스트라면 0-기반 서수, 정규면 **-1**. → **"지금 엑스트라 구간인가" 판정의 정공법**(`>= 0` 이면 엑스트라).
  - `int RemainingFailCount`(`:35-49`, 엑스트라 구간은 0 반환), `bool IsMissionFailed`(`:51`).
- **RxValue 구독 사례**: `RoundFailCountUiManager`(`RoundFailCountUiManager.cs:13`) — `RoundManager.Instance.RoundFailCount.OnChange += ...`(RxValue<int>). 값 변화 시 텍스트 갱신.
- **GlobalEventBus DTO(페이즈 아님, 종료/임무 신호)**: `OnBattleWinEventDto`(종료 승리), `OnBattleLoseEventDto`(종료 패배), **`OnMissionCompletedEventDto(ConfirmedMana, ConfirmedExperience)`**(`OnMissionCompletedEventDto.cs` — 정규 클리어 시 비-종료 임무완수 신호). **페이즈 전이 자체를 알리는 GlobalEventBus DTO는 없음** — 페이즈는 리스너 경유.
- **결론**: 퇴장 버튼의 "엑스트라 중에만 노출" 게이팅은 (i)`IStateListener`로 페이즈 진입 감지 + `CurrentExtraOrdinal >= 0` 확인, 또는 (ii)폴링 방식. 기존 UI는 리스너 패턴을 주로 씀.

### 질문 4 — 전장 종료(승리) 진입점

**도메인 표현**: 외부(UI)에서 전장을 승리로 끝내는 **공개 API가 존재한다.** 상태 강제 전환 메서드 `RequestStateChange`가 public이라, UI가 `BattleWin` 페이즈로 직접 전이시킬 수 있다. 승리 전용 래퍼 메서드는 따로 없다.

**코드 구조**:

- **`RequestStateChange(T nextState)` = public** (`StateBaseController.cs:133-144`, XML doc "외부에서 호출 가능"). 내부적으로 `NotifyExit(현재) → ChangeState(next) → NotifyEnter(next)`. `DebugMode`면 전이 로그.
- `RoundManager`는 `StateBaseController<PhaseType>` 상속 → `RoundManager.Instance.RequestStateChange(PhaseType.BattleWin)` 호출 가능.
- `BattleWin` 진입 시 부수동작: `RoundManager.OnStateEnter(BattleWin)` → `GlobalEventBus.Publish(new OnBattleWinEventDto())` (`RoundManager.cs:147-149`) → `BattleWinUiManager`가 승리 패널 표시 → 확인 시 씬 이탈(종료). 즉 `RequestStateChange(BattleWin)` 한 번이 **승리 정산 + 종료 UI 흐름 전체**를 트리거.
- **공개 래퍼 현황**: 페이즈 전이용 public 래퍼는 `SetReady()`(Maintenance→Ready, 가드 있음) 뿐. 승리/종료용 전용 래퍼는 없음 → 현재로선 `RequestStateChange(BattleWin)` 직접 호출이 유일 표면. (기존에도 엑스트라 패배가 `OnRoundLose`에서 `RequestStateChange(BattleWin)`로 승리 정산에 진입함 — `RoundManager.cs:301-304`. 즉 "엑스트라 중 BattleWin으로 종료" 흐름은 이미 코드에 선례 존재.)
- **주의(설계 관점, 사실 기록)**: `RequestStateChange`는 가드가 없어 어떤 상태에서도 강제 전이됨. 퇴장 버튼은 "엑스트라 구간 + 적절 페이즈"에서만 호출되도록 UI 측 게이팅(`CurrentExtraOrdinal >= 0`)이 필요. 전용 public 래퍼(예: `RoundManager.RequestBattleClearExit()`)를 둘지 `RequestStateChange` 직접 호출할지는 설계 선택.

---

## 데이터 흐름 (퇴장 버튼 → 승리 종료, 기존 표면 기준)

```
[엑스트라 구간] UI: CurrentExtraOrdinal >= 0 확인 → '클리어 확정 후 퇴장' 버튼 노출
   │ Button.onClick (인스펙터 UnityEvent)
   ▼
XxxUiManager.OnClickExit()  (신규, 패턴: ButtonHandler / BattleWinUiManager)
   │ 확인 다이얼로그 표시 (신규 — 기존 모달 없음, BattleWinUiManager 골격 차용)
   │   SetActive + DOTween + UniTaskCompletionSource(예/아니오)
   ├─ [아니오] 닫기
   └─ [예] RoundManager.Instance.RequestStateChange(PhaseType.BattleWin)   ← public API (StateBaseController.cs:136)
          │
          ▼
       RoundManager.OnStateEnter(BattleWin) → Publish(OnBattleWinEventDto)   (RoundManager.cs:148)
          └─▶ BattleWinUiManager: 승리 패널 → [확인] SceneDataManager.ClearAll + LoadScene("BattleFront")  (종료)
```

## 발견한 특이사항

- **확인 모달 전무**: 예/아니오 공용 다이얼로그 없음. `AlertManager`는 Debug.Log 스텁. 신규 필요(BattleWinUiManager 패턴 재사용 권장 — 단 이건 설계 결정).
- **버튼 배선 관행이 인스펙터 UnityEvent 중심**: SetReady를 호출하는 C# 코드가 없어 Ready 버튼이 코드 미경유로 배선됨. 신규 버튼도 프리팹/씬 인스펙터 작업이 수반됨(코드만으론 완결 안 됨).
- **`RequestStateChange` 무가드 public**: 편리하지만 임의 상태에서 강제 전이 가능 → UI 게이팅 책임이 호출자에 있음. 승리 종료 전용 가드 래퍼 부재.
- **엑스트라 종료 선례 존재**: 엑스트라 구간 패배(`OnRoundLose`)가 이미 `RequestStateChange(BattleWin)`로 승리 정산에 진입(`RoundManager.cs:299-304`). 퇴장 버튼도 같은 목적지(BattleWin)를 공유 — 정합적.
- **임무완수 vs 종료 신호 분리 완료**: `OnMissionCompletedEventDto`(비-종료, 보상 스냅샷 동봉) ↔ `OnBattleWinEventDto`(종료). 퇴장은 "종료" 쪽(BattleWin) 트리거. 보상 확정은 정규 클리어 시점에 이미 `PublishMissionCompleted`로 발행됨(`RoundManager.cs:359-364`).
- **페이즈 GlobalEventBus 부재**: 페이즈 관측은 반드시 리스너 등록 경유. 퇴장 버튼 게이팅을 이벤트로 하려면 없음 → 리스너 또는 폴링.

## 탐색 한계

- **씬(Battle.unity)의 실제 onClick 바인딩**: Ready 버튼·기타 버튼이 어떤 GameObject의 어떤 메서드에 인스펙터로 연결됐는지는 `.unity`/`.prefab` 직렬화 미파싱(코드 호출처 부재로 "인스펙터 배선"이라 추론). 정확한 버튼 GameObject 경로는 씬 인스펙터 확인 필요.
- **`GlobalTaskQueue`/`TaskQueueChannel.BattleUi` 내부**: 배틀 UI 직렬화 큐의 세부 동작(우선순위·중복 처리)은 미정독(패턴 사용례까지만).
- **`ExtraRoundConfig` 전체 스키마**: `Battlefield.ExtraRounds`(`enabled`, `baseRound`)는 RoundManager 사용처로만 확인. 필드 전량은 `BattlefieldData.cs` 재확인 필요(본 조사 범위 밖).
- **'퇴장 버튼 노출 조건의 정확한 페이즈'**: 엑스트라 구간의 어느 페이즈(Maintenance/Combat 등)에서 버튼을 노출·활성화할지는 UX 결정 — 기획 의사결정 대상(필요 시 planner 문의). 코드상 게이팅 수단(`CurrentExtraOrdinal`, `CurrentState`)만 사실로 제공.

> 본 응답을 *도메인 언어로만* 정리해야 한다면 §응답의 "도메인 표현"만 추려 **도메인 모드**로, *컴포넌트 책임+외부 표면*만 필요하면 **시스템 모드**로 재정리 가능.
