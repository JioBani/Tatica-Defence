# 전투UI — 시스템 관점

> 이 문서는 AI 에이전트가 코드 레이어에 맞게 이해하고 빠르게 코드를 찾아가도록 하는 시스템 관점 컨텍스트 문서다.
> 코드가 단일 진실이다. 이 문서는 코드를 재설명하지 않는다 — "인덱스 + α"에 한정한다.
>
> - **분류**: 기능(단순 구현) — 대응 UR 노드: `전장 (인게임)` 의 전투 화면 UI 표면(시너지 정보·유닛 스탯 패널·라운드 정보·소환 터미널 UI). 개별 도메인 노드(시너지·소환 터미널·유닛 스탯)의 *표시(view)* 측면을 한데 묶은 뷰 레이어 문서다.

## 1. 한 줄 정의

전장 도메인 매니저(시너지·마켓·라운드·유닛)가 노출하는 상태를 구독해 전투 화면에 시각화하고, 플레이어 입력(클릭)을 해당 매니저의 행동으로 위임하는 인게임 UI 뷰 레이어 — 비즈니스 로직은 보유하지 않는다.

## 2. 도메인 ↔ 코드 매핑

| 도메인 개념 | 코드 식별자 | 위치(파일 경로) | 책임 (한 줄) |
|------------|------------|----------------|-------------|
| 시너지 정보 UI 루트 | `SynergyInfoPanel` | `Assets/Scenes/Battle/Feature/Ui/SynergyInfo/Scripts/SynergyInfoPanel.cs` | 목록 패널·상세 패널 조율, 인디케이터 클릭 → 상세 표시 |
| 현재 전장 시너지 목록 표시 | `SynergyListPanel` / `SynergyIndicator` | `Ui/SynergyInfo/Scripts/SynergyListPanel.cs`, `SynergyIndicator.cs` | 목록 패널이 재계산 알림을 한 번 구독하고 표시·정렬을 갱신한다. 인디케이터는 티어 도트를 표시하고 클릭을 전달한다. |
| 배너와 승패 화면 표시 순서 | `BattleUiQueue` | `Assets/Game/Battle/Hud/Presentation/BattleUiQueue.cs` | 같은 BattleHud의 `RoundPhaseView`, `BattleVictoryView`, `BattleDefeatView`가 공유한다. HUD 비활성화 시 진행 중인 표시와 대기 중인 항목을 취소한다. [수명 관리](../refactoring/battle-lifetime.md) 참고. |
| 시너지 상세(효과·보유 소환수) | `SynergyDetailPanel` + 섹션 뷰 | `Ui/SynergyInfo/Scripts/SynergyDetailPanel.cs`, `SynergyDetailEffectSection.cs`, `SynergyDetailMemberList.cs` | 단일 표시 슬롯 라이프사이클, 효과 진행도·보유 소환수 섹션 위임 |
| 유닛 정보 패널 | `StatInfoPanel` / `StatCell` | `Ui/StatInfoPanel/Scripts/StatInfoPanel.cs`, `StatCell.cs` | 선택된 유닛의 능력치(메인·서브 스탯 셀)와 스킬 정보(이름·아이콘·설명)를 표시. 스킬 없는 유닛은 스킬 섹션 숨김. 합성 시 자동 갱신. 소환수·침략자 모두 동일 파이프라인 재사용 |
| 스탯 표기(이름·서식) | `UnitStatKindExtensions` | `Ui/StatInfoPanel/Scripts/UnitStatKindExtensions.cs` | `UnitStatKind` → 한국어 표시명·값 서식(% / 배수 등) |
| 라운드/페이즈 정보 표시 | `RoundPhaseView` / `RoundFailCountView` | `Ui/RoundInfos/RoundPhaseView.cs`, `RoundFailCountView.cs` | 페이즈 전환 배너, 남은 패배 횟수 표시 |
| 라운드 카운터(현재/전체) | `RoundCounterView` | `Ui/RoundInfos/RoundCounterView.cs` | 정규 라운드 중 `현재/전체` 분수를 상시 표시. 엑스트라·전장 종료 시 숨김. 적 진영 뷰 전환과 무관하게 페이즈 생명주기로 노출 갱신 |
| 라운드 카운터 분수 문자열 조립 | `RoundCounterFormatter` (순수 C#) | `Ui/RoundInfos/RoundCounterFormatter.cs` | `현재/전체` 분수 문자열 조립. 범위 밖 입력은 예외(엑스트라·종료 구간 숨김은 호출자 책임) |
| 남은 침략자 수 HUD | `RemainingInvaderCountView` | `Ui/RoundInfos/RemainingInvaderCountView.cs` | 전투 페이즈 진입 시 우상단 HUD 노출·`RemainingWaveAggressorCount` 구독. 이탈 시 해제·숨김 |
| 엑스트라 퇴장 버튼·확인 다이얼로그 | `ClearAndExitView` | `Ui/RoundInfos/ClearAndExitView.cs` | `IsExtraRoundActive` 구독 → 버튼 노출/숨김. 확인 클릭 → `ConfirmExtraClearAndExit()` 위임 |
| 전장 승리 정산 화면 | `BattleVictoryView` | `Ui/RoundInfos/BattleVictoryView.cs` | `OnBattleWinEventDto` 수신 → `BattleSettlementAssembler`로 정산 데이터 조립 → 정산 패널(클리어 라운드·기본 보상·엑스트라 배수) 표시·확인 후 로비 전환 |
| 정산 표시 데이터 계약(DTO) | `BattleSettlementResult` | `Ui/RoundInfos/BattleSettlementResult.cs` | 전투 정보(총 클리어 라운드·도달 엑스트라 회차)와 확정 기본 보상을 불변으로 보유. 엑스트라 배수·최종 보상은 `HasFinalReward` 플래그로 게이팅(SubFeature-29 연동 전에는 false) |
| 정산 데이터 조립 계층 | `BattleSettlementAssembler` (순수 C#) | `Ui/RoundInfos/BattleSettlementAssembler.cs` | 라운드 진행 스냅샷(`RoundIndex`·`CurrentExtraOrdinal`)과 확정 기본 보상 스냅샷을 받아 `BattleSettlementResult`를 조립. SF-29 최종 보상은 선택 입력(`ExtraFinalReward?`)으로 소비 — 값 계산은 하지 않는다 |
| 전장 패배 화면 | `BattleDefeatView` | `Ui/RoundInfos/BattleDefeatView.cs` | `OnBattleLoseEventDto` 수신 → 패배 패널 표시. 재도전(`OnRetryButtonClick`) / 로비(`OnLobbyButtonClick`) 두 선택지 제공 |
| 소환 터미널 UI | `SummonTerminalView` | `Ui/Market/SummonTerminalView.cs` | 마나·배치 상한·재스캔·스캔 잠금·터미널 열기/닫기 표시·위임 |
| 소환수 구매 슬롯 | `DefenderSlot` | `Ui/Market/DefenderSlot.cs` | 리롤된 마켓 슬롯(유닛·성급·역할군) 카드 표시 |
| 성급별 등장 확률 패널 | `StarRatesPanel` | `Ui/Market/StarRatesPanel.cs` | 레벨별 `StarProbabilityConfig` 확률 표시 |
| 배치 상한 표시 | `DefenderPlacementLimitText` | `Ui/Market/DefenderPlacementLimitText.cs` | 현재 배치 수 / 상한 표시(배치·라운드 변경 구독) |
| 카메라 전환·미리보기 | `BattlePerspectiveView` / `ButtonHandler` | `Ui/BattlePerspectiveView.cs`, `Ui/ButtonHandler.cs` | 아군/적군 진영 카메라 전환 버튼, 페이즈별 활성 제어. 라운드 카운터 표시는 `RoundCounterView`로 이관되어 뷰 전환과 분리됨 |

> 순수 기술 구성요소(`SynergyIndicatorRatioCalculator` — 비율 계산, `AlertLogger` — 알림 표시 stub)는 도메인 개념이 없어 §3 구조 맵에만 둔다.

## 3. 구조 맵 (위치 중심)

진입점부터. 대부분 `MonoBehaviour` 로, 도메인 매니저의 `RxValue.OnChange` 또는 `GlobalEventBus` / `IStateListener<RoundPhase>` 를 구독하는 수동 뷰다.

- **시너지 정보 UI** (`Ui/SynergyInfo/`): 루트 `SynergyInfoPanel` → `SynergyListPanel`(인디케이터 바인딩) → 클릭 → `SynergyDetailPanel.Show(SynergyActivation)`. 상세는 UIToolkit(UXML/USS, `SynergyInfo/Uxml/`) 기반이며 `SynergyDetailEffectSection`(효과·티어 진행도) + `SynergyDetailMemberList`(보유 소환수) 두 일반 클래스 섹션 뷰로 분할.
- **유닛 정보 패널** (`Ui/StatInfoPanel/`): 진입점 `StatInfoPanel.Show(Unit)` — `OnObjectSelectedEvent` 수신으로 표시, `OnDefenderFusedEventDto` 로 갱신. `MainStats`/서브 스탯을 `StatCell` 프리팹으로 인스턴스화. 스킬 섹션(`skillSection` GO)은 `UnitLoadoutAsset.Skill`이 null이면 비활성, 있으면 아이콘·이름·설명 바인딩(`BindSkill`). 일러스트 미설정 시 아이콘으로 폴백(`preserveAspect`).
- **라운드 정보** (`Ui/RoundInfos/`): `RoundPhaseView`(페이즈 배너, `IStateListener<RoundPhase>`), `RoundFailCountView`(남은 패배 횟수), `RoundCounterView`(현재/전체 라운드 카운터 — 정규 구간 상시 노출, 엑스트라·종료 숨김, `RoundCounterFormatter`로 분수 문자열 조립, 전장 정의 결손 시 `Debug.LogError`+숨김), `RemainingInvaderCountView`(전투 중 남은 침략자 수 HUD — Combat 진입 시 노출·`RemainingWaveAggressorCount` 구독, 이탈 시 해제, `waveSpawner`는 Inspector 주입), `BattleVictoryView`(정산 화면·로비 — `OnMissionCompletedEventDto`로 기본 보상 스냅샷 캐싱 후 `OnBattleWinEventDto` 수신 시 `BattleSettlementAssembler`로 조립·표시), `BattleDefeatView`(패배 결과·재도전/로비 2선택지, `OnBattleLoseEventDto` 구독), `ClearAndExitView`(엑스트라 퇴장 버튼·확인 다이얼로그, `IsExtraRoundActive.OnChange` 구독). 정산 조립 순수 C# 계층 — `BattleSettlementAssembler`(조립), `BattleSettlementResult`(불변 DTO), `ExtraFinalReward`(SF-29 결과 나르는 값 타입).
- **소환 터미널 UI** (`Ui/Market/`): `SummonTerminalView`(마나·**다음 수입 예상치**·레벨업·리롤·스캔잠금·슬라이드 토글 — `Mana`·`NextRoundIncomeEstimate` 구독), `DefenderSlot`(구매 카드), `StarRatesPanel`(확률), `DefenderPlacementLimitText`(배치 수), `ShopUiEventHandler`(구매 버튼 위임). 프리팹은 `Ui/Market/Prefebs/`.
- **카메라/뷰 전환** (`Ui/`): `BattlePerspectiveView`(진영 전환·라운드 적군 편성 정보, `IStateListener<RoundPhase>` — 라운드 카운터 표시는 `RoundCounterView`로 이관됨), `ButtonHandler`(적 진영 미리보기 카메라 트윈).
- **알림 stub**: `AlertLogger`(`SceneSingleton`) — `Ui/AlertLogger.cs`. 현재 `Debug.Log` 만 하는 placeholder.

### 3.1 제공 헬퍼 (다른 코드가 찾아오는 곳)

| 헬퍼 | 위치(파일 경로) | 이럴 때 쓴다 |
|------|----------------|-------------|
| `SynergyIndicatorRatioCalculator.CalculateRatios` | `Assets/Scenes/Battle/Feature/Ui/SynergyInfo/Scripts/SynergyIndicatorRatioCalculator.cs` | 시너지 티어 도트의 fill 비율을 카운트 기준으로 계산할 때(테스트 가능하도록 MonoBehaviour에서 분리) |
| `UnitStatKindExtensions.GetDisplayName` / `FormatStatValue` | `Assets/Scenes/Battle/Feature/Ui/StatInfoPanel/Scripts/UnitStatKindExtensions.cs` | `UnitStatKind` 를 한국어 표시명·UI 서식 문자열로 변환할 때 |
| `StatInfoPanel.Show(Unit)` / `Hide()` | `Assets/Scenes/Battle/Feature/Ui/StatInfoPanel/Scripts/StatInfoPanel.cs` | 특정 유닛의 스탯 패널을 외부에서 띄우거나 닫을 때 |
| `SynergyDetailPanel.Show(SynergyActivation)` / `Hide()` / `IsVisible` | `Assets/Scenes/Battle/Feature/Ui/SynergyInfo/Scripts/SynergyDetailPanel.cs` | 시너지 상세 패널을 외부에서 표시·제어할 때 |

### 3.2 의존 관계

- **밖으로 의존**:
  - 도메인 매니저(읽기/위임): `SynergyCoordinator`·`SynergyActivation`(시너지 — [구현](./시너지.md)), `SummonCoordinator`(소환 터미널, `Mana`/`Level`/`IsScanLocked`/`DefenderPlacementLimit` 등 `RxValue`), `RoundCoordinator`(라운드·페이즈), `SummonedUnitRoster`·`UnitGenerator`(소환수 배치)
  - 횡단 인프라: `GlobalEventBus`(선택·합성·승패·배치 변경 이벤트), `StateBase`/`IStateListener<RoundPhase>`(페이즈 전환), `SceneSingleton`, `Common.Data`(`SynergyAsset`·`UnitStatKind`·`StarProbabilityConfig`·`UnitLoadoutAsset`)
  - 외부 패키지: UnityEngine.UI / TMPro / UIToolkit(UIElements), DG.Tweening(연출), Cysharp UniTask(승패 확인 대기)
- **밖에서 의존**: 거의 없음 — 뷰 종단점이라 다른 시스템이 이 디렉토리를 참조하지 않는다. 다른 UI가 위 §3.1 헬퍼(스탯 서식·상세 패널 Show)를 가져다 쓰는 정도.

## 4. +α — 코드만 봐선 모르는 것

- **분할 의도 (뷰 ↔ 도메인)**: 이 디렉토리는 일관되게 *얇은 뷰* 다. 마나·티어·확률·배치 상한 등 어떤 수치/판정도 여기서 계산하지 않고 도메인 매니저의 `RxValue.OnChange` / 이벤트를 구독해 표시만 한다(각 파일 주석에 "비즈니스 로직은 …Manager가 담당" 명시). 클릭 핸들러(`OnClickLevelUp`, `OnClickReroll` 등)는 곧장 매니저 메서드로 위임한다.
- **분할 의도 (Service 분리)**: `SynergyIndicatorRatioCalculator` 는 비율 계산만 떼어내 MonoBehaviour 밖으로 빼서 유닛 테스트를 가능하게 한 의도적 분리(주석 명시). UI 본체는 테스트 어려운 표시만 남긴다.
- **분할 의도 (시너지 상세 UIToolkit)**: 시너지 상세만 UGUI가 아닌 UIToolkit(UXML/USS)로 구현되어, 진행도 노드/connector 의 시각 상태를 USS 클래스(`progress-node--passed/active/next` 등) 토글로 표현한다. 나머지 전투 UI는 UGUI(TMP/Image) 기반 — 혼용 상태.
- **도메인적 의도 (시너지 표시 규칙)**: 인디케이터는 카운트 1 이상인 시너지만 노출하고, 카운트는 매니저 측 유니크 기준을 그대로 따른다. 상세의 보유 소환수 목록은 시너지 종류(소환술사 효과/소환수 특성) 분기 없이 역참조 통로만 읽어, 누적 정보 없는 시너지는 자연히 빈 목록이 된다(`SynergyDetailMemberList` 주석).
- **분할 의도 (정산 조립 Assembler 분리)**: `BattleVictoryView`에서 조립 책임을 `BattleSettlementAssembler`(순수 C#)로 분리해 뷰는 표시만 한다. Assembler는 RoundCoordinator 스냅샷(전투 정보)과 확정 보상 스냅샷(이벤트 DTO)을 받아 불변 DTO를 반환하며, SF-29 연동 전까지는 `finalReward = null`을 넘겨 기본 보상만 담는다. SF-29가 `ExtraFinalReward`를 계산해 주면 같은 Assembler에 값만 채워 넣어 배수·최종 보상이 활성화되는 게이팅 구조(`HasFinalReward`).
- **비자명한 제약 (StatInfoPanel — 일러스트 폴백)**: `UnitAsset.Illustration`이 null이면 `Icon`으로 폴백한다(침략자·아트 미확정 유닛은 상시 케이스). `illustrationImage`는 `preserveAspect = true`라 아이콘이 채워져도 비율 왜곡 없이 렌더된다. 정식 일러스트가 나중에 채워지면 소스 교체만으로 자동 승급.
- **비자명한 제약 (StatInfoPanel — 캔버스 렌더모드별 이벤트 카메라)**: `ScreenPointToLocalPointInRectangle` 호출 시 캔버스 렌더 모드에 따라 전달 카메라가 달라야 한다. **ScreenSpaceOverlay**이면 반드시 `null`을, **ScreenSpaceCamera / WorldSpace**이면 `canvas.worldCamera`를 넘긴다. 역으로 넘기면 좌표 변환이 폭주해 패널이 화면 밖에 배치된다 — 이 분기를 건드릴 때 `_canvas.renderMode` 조건을 보존해야 한다.
- **분할 의도 (라운드 카운터 ↔ 뷰 전환 분리)**: 기존에 `BattlePerspectiveView`(적 진영 뷰 전환 버튼)가 라운드 번호 텍스트(`roundText`)를 함께 관리했다 — 적 진영 뷰가 아닐 때 카운터도 갱신되지 않는 묵시적 결합. `RoundCounterView`를 독립 컴포넌트로 분리해 카운터가 뷰 전환과 무관하게 페이즈 생명주기만으로 갱신되도록 한다. `BattlePerspectiveView`에는 라운드 카운터 텍스트(`roundText`) 필드와 갱신 코드가 더 이상 존재하지 않는다.
- **비자명한 제약 (RoundCounterFormatter 계약 분리)**: `RoundCounterFormatter.Build`는 유효한 정규 구간(1 ≤ currentRound ≤ normalRoundCount) 입력만 처리하고 범위 밖 입력은 `ArgumentOutOfRangeException`을 던진다. 엑스트라·종료 구간에서의 숨김은 formatter가 아닌 호출자(`RoundCounterView.RefreshCounter`)의 책임이다 — formatter에 숨김 분기를 두지 않아 단일 책임을 유지한다.
- **비자명한 제약 (RemainingInvaderCountView — 싱글톤 아닌 Inspector 주입)**: `WaveSpawner`는 씬 단일 싱글톤이지만 `RemainingInvaderCountView`는 `.Instance`로 접근하지 않고 `[SerializeField] waveSpawner`로 Inspector에서 씬 직결 주입을 받는다. `RxValue` 구독 후 첫 값은 자동 통지가 없으므로 구독 직후 `UpdateText()`를 수동 1회 호출해 초기 표시를 맞춘다.
- **비자명한 제약/관례**:
  - `AlertLogger` 는 현재 `Debug.Log` 만 하는 placeholder — 실제 토스트/알림 UI는 미구현.
  - `ShopUiEventHandler` 는 임시 데이터(`tempUnitLoadout`)로 소환수를 생성하며 대기석 확인 위치에 대한 TODO 가 남아 있다(실험/임시 경로).
  - `Ui/Market/Prefebs/` 폴더명은 오타(Prefabs)지만 실제 경로이므로 그대로 사용한다.
  - 다수 패널이 `[DefaultExecutionOrder(100)]` 로 도메인 매니저(`SynergyCoordinator` 등) 초기화 이후 `Start`/`OnEnable` 가 돌도록 실행 순서를 강제한다.

## 5. 레이어 링크

- 전역 네비게이션: [index.md](../index.md)
- 대응 사용자 기능: [game-system.md](../ur/game-system.md) 의 `전장 (인게임)` — 특히 `시너지`(시너지 카운트·UI), `소환 터미널`, `유닛 스탯 & 데미지`, `라운드 & 페이즈` 노드의 화면 표시 측면
