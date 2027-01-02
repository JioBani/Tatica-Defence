# 컨텍스트 문서 인덱스

캐릭터와 연결된 코드는 Unity의 **Tools → 콘텐츠 탐색기**에서 ID·이름으로 찾는다. [전용·공유 자료를 따라가는 법](refactoring/architecture.md#연결된-파일을-찾는-법)과 [폴더 배치 기준](refactoring/architecture.md#폴더-구조)을 함께 확인한다.

> AI 에이전트용 네비게이션 진입점. 사용자 기능 계층(UR), 기능/인프라 시스템 문서, 제공 헬퍼를 한곳에서 찾는다.

## 작업 시작

**새 파일과 이동 경로는 [아키텍처와 폴더 구조](./refactoring/architecture.md#폴더-구조)에서 결정한다.** 현재 파일은 아래 헬퍼 인덱스와 [전장 맵](./battlefield-architecture-map.md), [공통 기반 맵](./common-architecture-map.md)에서 찾는다. 이관 중에는 실제 코드와 에셋으로 연결을 확인한다.

캐릭터의 연결을 확인할 때는 [소환술사별 출전 구성](../../Assets/Game/Summoners)에서 시작한다. [소환수](../../Assets/Game/Summons)와 [침략자](../../Assets/Game/Invaders)는 각 폴더의 `Definition`에서 설정과 표시 자료를 따라간다. [공용 능력치 표](../../Assets/Game/Content/Units/StatTables)와 [전장 구성](../../Assets/Game/Content/Battlefields)은 Content에 있다.

## 설계와 이관

- [2차 리팩토링](./refactoring/second-pass.md) — 편성에서 후보를 만드는 과정, 단계 순서와 독립 시험 기준
- [전체 아키텍처 설계 및 리팩토링 계획서](./refactoring/README.md) — 진행 단계, 설계 결정, 용어 이관과 검증 기준
- [공통 설계 원칙](./refactoring/design-principles.md) — 기능별 레이어드 아키텍처와 참조 방향, 디자인 패턴 적용 기준
- [라운드 진행과 효과 훅 설계](./refactoring/round-and-effect-hooks.md) — 라운드별 처리 순서, 사건 반응, 지속 조건과 계산 개입
- [명명 규칙과 기획 용어](./refactoring/naming.md) · [C# 코드 컨벤션](../code%20convention/code%20convention.md) — 기존 코드와 신규 코드에 적용
- [Phase 2 개발 표준](./refactoring/development-standard.md) — AI 작업 절차와 검증 범위
- [어셈블리 경계와 이관 기준](./refactoring/assembly-boundaries.md) — 목표 참조 방향, 콘텐츠 배치와 라운드 시범 검증 기준
- [Phase 3 회귀 기준](./refactoring/regression-baseline.md) — 대표 전장, 회차와 재도전 순서, 이관 전 실행 기록
- [Phase 4 시범 이관](./refactoring/pilot.md) — 회차와 페이즈의 소유자, 102번 창술사 자료, 배치 칸 개명과 이관 전후 검증
- [Phase 5 전장 수명과 공통 코드](./refactoring/battle-lifetime.md) — 이벤트 소유자, 화면 대기열, 풀 재사용, 타이머와 훅 연결
- [Phase 6 라운드와 웨이브](./system/라운드와페이즈.md) — 페이즈 소유권, 회차와 시도, 웨이브 선택과 승패 정산
- [이관 사례](./refactoring/folder-layout.md) · [이관 경로 미리보기](./refactoring/folder-preview.html) — 실제 프로젝트 파일 696개 기준
- 사용자 기능 계층(UR): [ur/game-system.md](./ur/game-system.md)

## 기능 시스템 문서 (UR 매핑)

| 기능 | 대응 UR 노드 | 시스템 문서 |
|------|-------------|------------|
| 라운드와 페이즈 | 전장 > 라운드 & 페이즈 | [system](./system/라운드와페이즈.md) |
| 생명 크리스탈 | 전장 > 라운드 & 페이즈 (패배 조건) | [system](./system/생명크리스탈.md) |
| 소환 터미널 | 전장 > 소환 터미널 | [system](./system/소환터미널.md) |
| 소환수 | 전장 > 소환수 | [system](./system/소환수.md) |
| 대기석 | 전장 > 소환수 > 배치 & 라이프사이클 | [system](./system/대기석.md) |
| 배치 드롭존 | 전장 > 소환수 > 배치 & 라이프사이클 | [system](./system/배치드롭존.md) |
| 합성 | 전장 > 소환수 > 합성(승급) | [system](./system/합성.md) |
| 공격과 타겟팅 | 전장 > 소환수 > 소환수 동작 | [system](./system/공격과타겟팅.md) |
| 스킬 | 전장 > 소환수 > 소환수 동작 | [system](./system/스킬.md) |
| 행동 상태 | 전장 > 소환수 > 소환수 동작 | [system](./system/행동상태.md) |
| 유닛 공통(스탯) | 전장 > 유닛 스탯 & 데미지 > 능력치 & 스탯 구조 | [system](./system/유닛공통.md) |
| 데미지 계산 | 전장 > 유닛 스탯 & 데미지 > 데미지 계산 | [system](./system/데미지계산.md) |
| 시너지 | 전장 > 시너지 | [system](./system/시너지.md) |
| 소환수 특성 | 전장 > 시너지 > 소환수 특성 | [system](./system/소환수특성.md) |
| 침략자 | 전장 > 침략자 & 웨이브 | [system](./system/침략자.md) |
| 소환술사 | 전장 > 소환술사 | [system](./system/소환술사.md) |
| 전투 UI | 전장 (전투 UI) | [system](./system/전투UI.md) |

## 시스템 인프라 (UR 미매핑)

| 인프라 | 시스템 문서 |
|--------|------------|
| StatusEffect (상태이상 프레임워크) | [infra](./system/infra/StatusEffect.md) |
| 투사체 | [infra](./system/infra/투사체.md) |
| EventBus (전장별 사건 통지) | [infra](./system/infra/EventBus.md) |
| StateBase (상태 머신 베이스) | [infra](./system/infra/StateBase.md) |
| ObjectPool (오브젝트 풀) | [infra](./system/infra/ObjectPool.md) |
| Rx (관찰 가능 값) | [infra](./system/infra/Rx.md) |
| 씬 진입과 재시작 (BattleStart·BattleExit) | [infra](./system/infra/씬수명과접근.md) |
| Draggable (드래그 앤 드롭/드롭존) | [infra](./system/infra/Draggable.md) |
| 비동기와 타이밍 (Timer·BattleUiQueue·Repeater 등) | [infra](./system/infra/비동기와타이밍.md) |
| 공용 유틸리티 (직렬화·인스펙터·확장 등 묶음) | [infra](./system/infra/공용유틸리티.md) |

## 헬퍼 인덱스

아래 표는 이관 전 구현을 찾는 데 쓴다. 신규 구현은 [이관 중 작업](./refactoring/architecture.md#이관-중-작업)을 따른다.

> "이 기능이 필요할 때 여기" — 전 문서의 제공 헬퍼 모음. 컴포넌트 단위로 묶고 주요 진입점을 사용 열에 적는다.

### 전장 기능

씬이나 풀에 화면을 추가할 때는 [의존성 주입 사례](refactoring/architecture.md#전장에-기능을-연결하는-법)를 참고한다. 값을 표시하는 컴포넌트는 조회 계약으로 상태를 받는다.

| 헬퍼 | 소속 | 위치(파일 경로) | 이럴 때 쓴다 |
|------|------|----------------|-------------|
| `RoundProgress` | 라운드와 페이즈 | `Assets/Game/Battle/Rounds/Domain/RoundProgress.cs` | 페이즈, 회차와 시도, 누적 패배와 정규·엑스트라 종료 규칙 |
| `RoundFlow` | 라운드와 페이즈 | `Assets/Game/Battle/Rounds/Application/RoundFlow.cs` | 회차 변경, 임무 완수, 승패 통지와 페이즈 전환의 순서 |
| `RoundCoordinator` | 라운드와 페이즈 | `Assets/Game/Battle/Rounds/Infrastructure/Contracts/RoundCoordinator.cs` | Unity 시간 대기, 에셋 조회, 이벤트, 기존 화면의 행동 요청과 페이즈 구독 |
| `WaveSpawner` | 라운드와 페이즈 | `Assets/Game/Battle/Waves/Infrastructure/WaveSpawner.cs` | 남은 침략자 수, 생성 예약과 전멸 통지 |
| `WavePlanAssembler.Assemble` | 라운드와 페이즈 | `Assets/Game/Battle/Waves/Application/Contracts/WavePlanAssembler.cs` | `RoundDefinition`를 종류+성급 그룹·총 마릿수 DTO로 조립. 다음 웨이브 프리뷰·상세 창 공유 지점 (순수 C#) |
| `ExtraRoundDifficultyScaler.GetDifficultyPercent` | 라운드와 페이즈 | `Assets/Game/Content/Battlefields/ExtraRoundDifficultyScaler.cs` | 엑스트라 회차 서수·구성으로 난이도 배수(비율 수정자 값) 산출 (순수 C#) |
| `MissionCompleted` | 라운드와 페이즈 | `Assets/Game/Battle/Rounds/Infrastructure/Contracts/MissionCompleted.cs` | 임무 완수(승리 확정) 구독. 확정 보상(`ConfirmedMana`·`ConfirmedExperience`) 수신 시 |
| `IRoundStatus.IsExtraActive` | 라운드와 페이즈 | `Assets/Game/Battle/Rounds/Application/Contracts/IRoundStatus.cs` | 엑스트라 상태 조회와 변경 구독 |
| `IRoundFlow.TryExitWithVictory()` | 라운드와 페이즈 | `Assets/Game/Battle/Rounds/Application/Contracts/IRoundFlow.cs` | 엑스트라 정산 후 퇴장 요청 |
| `ISummonTerminal` / `ISummonTerminalStatus` / `ISummonOffers` | 소환 터미널 | `Assets/Game/Battle/SummonTerminal/Application/Contracts/` | 구매·스캔·잠금·배치 한도·환원과 판매 가능 목록 변경 |
| `IEconomy` | 전장 경제 | `Assets/Game/Battle/Economy/Application/Contracts/` | 마나·다음 수입·소환 비용·환원액 조회 |
| `SummonedUnitRoster` | 소환수 | `Assets/Game/Battle/Units/Infrastructure/Contracts/SummonedUnitRoster.cs` | 생성 건별 소환수 조회, 전장 배치 목록과 반환 |
| `SummonedUnit` | 소환수 | `Assets/Game/Battle/Units/Infrastructure/Contracts/SummonedUnit.cs` | 스폰에 부여한 시너지 목록 조회 |
| `IDeployment` | 대기석과 배치 | `Assets/Game/Battle/Deployment/Application/Contracts/IDeployment.cs` | 칸 점유, 대기석 조회, 배치·교환 요청 |
| `DeploymentBoard` | 배치 | `Assets/Game/Battle/Deployment/Domain/DeploymentBoard.cs` | 논리 칸과 생성 ID별 위치 관리 |
| `InvaderGrid.FindEmptyCell` | 배치 드롭존 | `Assets/Game/Battle/Waves/Presentation/InvaderGrid.cs` | 침략자 측 빈 배치 칸 조회 |
| `FusionFlow` | 합성 | `Assets/Game/Battle/Fusion/Application/FusionFlow.cs` | 연쇄 승급과 강화, 재료 회수·통지 |
| `BasicFusionRule` / `EnhancementRule` | 합성 | `Assets/Game/Battle/Fusion/Domain/` | 그룹 선택, 강화 가능 여부와 강화량 |
| `Attacker` (`OnAttackHitEvent`·`OnTargetEnter/Exit`) | 공격과 타겟팅 | `Assets/Game/Battle/Combat/Infrastructure/Attacker.cs` | 공격 적중/타겟 획득 구독 |
| `CombatResolver.FindNearestTarget` | 공격과 타겟팅 | `Assets/Game/Battle/Combat/Application/CombatResolver.cs` | 후보 좌표에서 가장 가까운 항목의 위치 번호 조회 |
| `Victim.Hit` | 공격과 타겟팅 | `Assets/Game/Battle/Combat/Infrastructure/Victim.cs` | 피해 적용 + 적중 통지 |
| `CombatResolver.ResolveDamage` | 데미지 계산 | `Assets/Game/Battle/Combat/Application/CombatResolver.cs` | 입력과 난수에 따라 치명타를 정하고 공통 피해 규칙 호출 |
| `SkillCoefficient.Evaluate` | 데미지 계산 | `Assets/Game/Content/Skills/SkillCoefficient.cs` | 스킬 계수+시전자 스탯으로 기본 데미지 산출 |
| `SkillCasting` / `ISkill` | 스킬 | `Assets/Game/Battle/Skills/Application/` | 스킬 시전과 개별 실행 건의 종료 |
| `SkillRegistry.Create` / `SkillCaster.ResetCooldown` | 스킬 | `Assets/Game/Battle/Bootstrap/SkillRegistry.cs`, `Assets/Game/Battle/Skills/Infrastructure/SkillCaster.cs` | 스킬 조립과 대기 시간 초기화 |
| `UnitActionProgress` | 행동 상태 | `Assets/Game/Battle/Units/Domain/UnitActionProgress.cs` | 체력/타겟/페이즈 입력으로 다음 행동 상태 판정(MonoBehaviour 없이) |
| `IUnitStats` / `UnitStatSheet` | 유닛 공통 | `Assets/Game/Battle/Units/Application/` | 능력치와 체력 조회, 출처별 수정, 피해·회복, 승급·강화 |
| `UnitGenerator.Generate*` | 유닛 공통 | `Assets/Game/Battle/Units/Infrastructure/Contracts/UnitGenerator.cs` | 종류별 유닛 인스턴스 풀 스폰 |
| `SynergySession` / `BattleSynergies.Registrations` | 시너지 | `Assets/Game/Battle/Synergies/Application/`, `Assets/Game/Battle/Bootstrap/BattleSynergies.cs` | 전장 구성과 효과 적용, 동작 키별 구현 추적 |
| `EffectReactionQueue` / `IEffectReaction<TEvent>` | 상태효과 | `Assets/Game/Battle/Effects/Application/` | 효과 순서와 연쇄 행동, 재귀 발동 방지 |
| `SynergyCoordinator.SynergyActivations/SynergyMembers` | 시너지 | `Assets/Game/Battle/Synergies/Infrastructure/Contracts/SynergyCoordinator.cs` | UI에서 시너지 티어·소속 조회 |
| `SummonTraitDraw.Draw` | 소환수 특성 | `Assets/Game/Battle/Synergies/Application/SummonTraitDraw.cs` | 소환수 풀에 특성 균등 랜덤 배정 |
| `SummonerRoster` | 소환술사 | `Assets/Game/Battle/Units/Infrastructure/Contracts/SummonerRoster.cs` | 편성 주입·소환술사 목록 조회(`SetFormation`·`Summoners`) |
| `InvaderPreview` / `NextWaveView` | 침략자 | `Assets/Game/Battle/Waves/Presentation/` | 웨이브 미리보기와 등장 수 표시 |
| `SynergyIndicatorRatioCalculator` / `StatInfoPanel` / `SynergyDetailPanel` | 전투 UI | `Assets/Game/Battle/Synergies/Presentation/`과 `Units/Presentation/Stats/` | 시너지 도트 비율 계산·스탯/시너지 패널 표시 |

### 인프라

| 헬퍼 | 소속 | 위치(파일 경로) | 이럴 때 쓴다 |
|------|------|----------------|-------------|
| `StatusEffect` / `StatusEffectController` / `StatusEffectHookProvider<T>` / `IStatusEffectHook` | StatusEffect | `Assets/Game/Battle/Effects/Infrastructure/Contracts/` | 새 상태이상·효과 관리·반응 지점 추가 시 상속 |
| `ProjectileGenerator.Launch` / `ProjectileFlight` | 투사체 | `Assets/Game/Battle/Combat/Infrastructure/`, `Assets/Game/Battle/Combat/Application/` | 발사·추적·적중 및 취소 |
| `EventBus.Subscribe/Publish` / `IGameEvent` | EventBus | `Assets/Game/Shared/EventBus.cs` | 전장 안에서 사건 수신·발행, 새 이벤트 정의 |
| `IStateSource<T>` / `IStateListener<T>` / `StateAnimator<T>` | StateBase | `Assets/Game/Shared/` | 현재 상태 조회, 상태 구독과 애니메이션 연결 |
| `ObjectPooler.Spawn/SpawnUI/DeSpawn` / `Poolable` | ObjectPool | `Assets/Game/Shared/Infrastructure/` | 오브젝트 풀 대여/반납 |
| `RxValue<T>` (`OnChange`·`Value`) | Rx | `Assets/Game/Shared/RxValue.cs` | 상태 값 보유·변경 통지(반응형) |
| `BattleEntry` / `BattleStart` / `IBattleExit` | 씬 수명과 접근 | `Assets/Game/Battle/Rounds/`, `Assets/Game/GameFlow/Infrastructure/` | 편성·전장 입력과 정산 후 재시작·복귀 |
| `Draggable2D` / `DropZone2D` / `ExclusiveDropZone2D` / `IDropRule` | Draggable | `Assets/Game/Shared/Infrastructure/` | 드래그 이동·드롭존·단일 점유 슬롯·수용 규칙 주입 |
| `TimerScheduler` / `DynamicRepeater` | 비동기와 타이밍 | `Assets/Game/Shared/Infrastructure/` | 타이머와 주기 반복, 취소와 해제 |
| `BattleUiQueue` | 전투 UI | `Assets/Game/Battle/Hud/Presentation/Contracts/BattleUiQueue.cs` | 한 HUD 안에서 배너와 승패 화면을 순서대로 표시하고 종료 시 취소 |
| `SafeIterationList<T>` / `SerializableDictionary` / `BubbleMessageSpawner` / `Selectable2D` / `Fraction` 외 | 공용 유틸리티 | [공통 기반 맵](common-architecture-map.md) | 순회 중 수정 안전 리스트·직렬화·말풍선·선택·진영 enum 등 (전체는 문서 참조) |
