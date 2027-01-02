# Tatica Defence 아키텍처와 폴더 구조

2027-01-01 · 승인한 목표 구조 · [현재 구현 인덱스](../index.md) · [이관 계획](README.md) · [설계 원칙](design-principles.md) · [라운드와 훅](round-and-effect-hooks.md)

**새 파일을 만들거나 옮길 때 이 문서에서 소유자와 경로를 결정한다.** [파일명과 네임스페이스](naming.md#파일과-네임스페이스)는 소유자에 맞춰 정한다. 현재 연결은 `Assets/Game`의 코드와 에셋에서 확인한다. [이관 사례](folder-layout.md)와 [경로 미리보기](folder-preview.html)는 변경 전후를 비교하는 자료다.

## 폴더 구조

현재 일러스트·캐릭터·밸런스 자료와 ID는 교체 예정인 테스트용 예시다. 아래 실제 경로는 파일 배치의 예로 쓴다. 공통 규칙과 독립 테스트는 특정 캐릭터명이나 현재 에셋 경로, 수량, ID 값에 의존하지 않는다.

변경 이유에 따라 파일의 소유자를 정한다. “모든 스킬의 대기 시간 처리”는 시스템, “이 소환술사의 검격만 두 번 적중”은 소환술사, “여러 유닛이 쓰는 불화살의 폭발”은 불화살 자체가 소유한다.

```text
Assets/
├── Game/
│   ├── Assemblies/        코드 소속과 참조를 정하는 어셈블리 정의 파일
│   ├── GameFlow/          진입과 복귀, 모듈 간 전달
│   ├── Formation/         출전 편성
│   ├── Campaign/          전장 개방과 진행 기록
│   ├── Progression/       수집, 육성, 연구와 보유 재화
│   ├── Battle/            한 판의 시스템과 공통 실행 규칙
│   ├── Summoners/         소환술사별 정의, 전용 구현과 리소스
│   ├── Summons/           소환수별 정의, 전용 구현과 리소스
│   ├── Invaders/          침략자와 보스별 정의, 전용 구현과 리소스
│   ├── Skills/            독립 스킬별 정의와 구현
│   ├── Effects/           독립 효과별 정의와 구현
│   ├── Synergies/         독립 시너지와 소환수 특성
│   ├── TacticalSupport/   전술 지원 항목별 정의와 구현
│   ├── Content/           공용 정의 타입, ID, 변환기, 수치표와 공용 제작 자료
│   └── Shared/            게임 규칙에 의존하지 않는 도구
├── Scenes/                씬과 씬 전용 데이터
├── Editor/                제작 도구와 콘텐츠 탐색기
├── Tests/Editor/          Game 아래 소유자 경로를 따라가는 편집 모드 테스트
└── QA/Editor/             실제 게임을 조작하고 관측하는 API와 명세
```

구현이 필요한 경로부터 만든다. 외부 패키지와 설정, 경로로 로드하는 기존 Resources는 별도로 관리한다. 폴더는 파일을 찾기 위한 분류다. 모듈과 어셈블리 경계는 아래 의존 방향으로 판단한다. [어셈블리 배치](assembly-boundaries.md#4-파일-배치)에 따라 소속을 결정한다. 정의 파일은 첫 코드와 테스트를 추가할 때 함께 만든다.

### 시범 이관에서 찾을 경로

| 찾는 대상 | 소유 경로 | 연결 |
|---|---|---|
| 유닛 행동과 능력치 | `Game/Battle/Units/Domain/`과 `Application/` | [행동](../system/행동상태.md)의 원본은 `UnitActionProgress`, [능력치](../system/유닛공통.md)의 원본은 `UnitStats`다. 성급표와 변환은 `Game/Content/Units/`가 소유한다. |
| 대상 선택, 피해와 비행 | `Game/Battle/Combat/` | 판정은 Domain, 진행은 Application, 프리팹·물리 연결은 Infrastructure에 둔다. [투사체 수명](units-and-combat.md#풀과-투사체)은 전투 시도와 유닛 생성 건을 함께 구별한다. |
| 공용 스킬의 실제 사례 | `Game/Skills/불화살/` | [불화살](../system/스킬.md)의 설정은 Domain, 실행은 Application, 전용 에셋 변환은 Infrastructure, 말풍선은 Presentation에 있다. 스킬 공통 코드는 `Game/Battle/Skills/`에 있다. |
| 스킬 동작 등록 | `Game/Battle/Bootstrap/BattleSkills.cs` | 구현 연결은 `Registrations`를 사용한다. 수치만 바꾸는 경우 에셋만 추가한다. |
| 페이즈 열거형 `RoundPhase` | `Game/Battle/Rounds/Domain/Contracts/` | 여러 기능이 읽는 Battle.Values. 회차를 바꾸는 구현은 상위 Domain에 둔다. |
| 진행 순서와 화면 관측값 | `Game/Battle/Rounds/Application/`과 그 아래 `Contracts/` | `RoundFlow`가 진행을 조율한다. `IRoundHost` 구현은 `Rounds/Infrastructure/Contracts/RoundCoordinator.cs`에 있다. |
| 회차와 페이즈 | `Game/Battle/Rounds/Domain/RoundProgress.cs` | 회차와 시도는 1부터 센다. 배열 위치는 0부터 센다. `RoundCoordinator`는 `IStateListener`를 연결하고 진행 상태는 Domain에서 읽는다. |
| 전장 시작 입력 | `Game/Battle/Rounds/Application/Contracts/BattleStart.cs` | 전장과 편성 정의를 한 판에 고정한다. 입력을 만드는 `BattleEntry`는 `Rounds/Infrastructure/Contracts`에 둔다. |
| 전장 재시작과 복귀 | `Game/GameFlow/Infrastructure/BattleExit.cs` | 전장이 소유한 `IBattleExit`를 구현한다. 로드할 씬 이름과 이동 방식은 GameFlow가 결정한다. |
| 전장 종료 결과와 기본 보상 | `Game/Battle/Rounds/Domain/Contracts/BattleResult.cs`, `BattleReward.cs` | 전장 바깥으로 넘길 결과 값이다. UI 레이블이나 연출 정보는 화면이 소유한다. |
| 유닛과 프리팹 | `Game/Battle/Units/Infrastructure/` | `Contracts/`에는 다른 Unity 연결부가 참조하는 유닛과 로스터, `Prefabs/`에는 공통 유닛과 진영별 프리팹을 둔다. |
| 웨이브 | `Game/Battle/Waves/` | `WavePlan`은 이번 회차의 구성을 제공한다. 실제 생성은 `Infrastructure/WaveSpawner`, 정비 미리보기는 `Presentation/NextWaveView`에서 처리한다. |
| 배치와 합성 | `Game/Battle/Deployment/`와 `Game/Battle/Fusion/` | 칸 점유와 생성 ID는 배치에서 관리한다. 합성은 현재 후보와 칸 순서를 읽고 재료 회수와 승급을 요청한다. |
| 배치 칸과 프리팹 | `Game/Battle/Deployment/Presentation/`과 그 아래 `Prefabs/` | 배치 입력과 화면이 소유한다. 침략자 미리보기 칸 `InvaderCell`은 `Game/Battle/Waves/Presentation/`에 둔다. |
| 소환수 32종 중 102번 창술사 | `Game/Summons/102_창술사/Definition/`과 `Visuals/` | 시트 입력은 `Visuals/Sprites`, 생성 결과는 `Visuals/Animation`, 초상화는 `Visuals/Portraits`에 둔다. |
| 녹서스 소환술사 | `Game/Summoners/녹서스/` | `Definition/녹서스 출전구성.asset`에서 소환술사와 유닛을 찾는다. `녹서스 소환술사.asset`의 `summonerEffect`는 `Synergy/녹서스.asset`을 가리키고 `summonPool`은 소환수 8종을 가리킨다. |
| 공뇽 | `Game/Invaders/공뇽/Definition/` | 출전 구성과 유닛, 이 침략자만 쓰는 능력치 표를 함께 둔다. |
| 경제와 터미널 설정 | `Game/Content/Economy/`, `Game/Content/SummonTerminal/` | 수입은 `ManaIncome.asset`, 배치 한도와 성급 확률은 `DeploymentLimits.asset`과 `StarRates.asset`에서 조정한다. 유닛별 가격표는 출전 구성에서 읽는다. |
| 공용 능력치와 전장 | `Game/Content/Units/StatTables/`, `Game/Content/Battlefields/` | 여러 소환수가 읽는 표와 전장별 웨이브 구성을 각각 관리한다. |

각 경로는 `Assets/` 기준이다. [시범 이관](pilot.md)과 [시스템별 이관 상태](README.md#시스템별-이관-상태)에서 실제 적용 범위와 임시 의존을 확인한다.

소환수의 정의 파일명은 `102_창술사 유닛.asset`, `102_창술사 출전구성.asset`처럼 폴더명 뒤에 역할을 쓴다. 공뇽과 ID가 모두 0인 소환술사 4명은 기존 고유 이름을 유지한다. 에셋은 Unity 참조로 연결한다. 소환수가 받을 심상은 스폰 시 소환술사 정의에서 결정한다. 유닛 에셋에 심상을 복사하면 소환술사를 바꿔도 옛 효과가 남는다.

### 공용 정의와 도구

- `Game/Content/<기능>/`의 순수 정의와 ID는 `Tatica.Content`가 소유한다. 같은 폴더 아래 `Infrastructure/`의 에셋 타입과 변환기는 `Tatica.Content.Unity`에 속한다. 예를 들어 `Battlefields/Infrastructure/BattlefieldAsset.cs`와 `Battlefields/BattlefieldDefinition.cs`를 함께 본다.
- 전장 지형은 `Content/Battlefields/Terrain`, 여러 효과가 쓰는 원화는 `Content/Effects/Sprites`에 둔다. HUD, 유닛 체력 바, 투사체 등 단일 기능이 소유한 그림과 프리팹은 그 기능의 표시 또는 생성 코드와 함께 둔다.
- 공유 도구는 `Game/Shared/`에 둔다. Unity 연결이 필요하면 `Game/Shared/Infrastructure/`, 인스펙터와 드로어는 `Assets/Editor/Shared/`에서 찾는다. [공통 기반 맵](../common-architecture-map.md)에 실제 타입과 사용처를 정리했다.
- 소환수 공용 표는 `Content/Units/StatTables/소환수 스탯.asset` 하나다. 고유 설정이 필요한 항목은 해당 정의의 참조를 바꾼다.

### 수명에 따라 위치를 정하는 경우

여러 화면이 공유하는 기능도 그 화면을 모두 포함하는 소유자가 한 곳이면 그곳에 둔다. 라운드 배너와 승패 창은 `BattleHud`가 함께 관리하므로 연출 대기열은 `Assets/Game/Battle/Hud/Presentation/`에 둔다. 화면을 다시 열면 이전 화면의 대기 작업이 없어야 한다. 카메라 연출은 `Battle/CameraControl/Presentation/`에 둔다. 네임스페이스 마지막 이름에 `CameraControl`을 사용해 `UnityEngine.Camera`와 구분한다. [전장 화면별 위치](../system/전투UI.md)를 참고한다.

기존 공용 상태효과 컨트롤러에 연결하더라도 전장의 공격자나 행동 상태 타입을 읽으면 `Assets/Game/Battle/Effects/Infrastructure/`가 소유한다. 전장용 상태효과와 공급자 기반은 `Battle/Effects/Infrastructure/Contracts/`에서 찾는다. `AttackContext`는 연결부에서만 읽는다. 전용 효과에는 `AttackHit`과 생성 ID를 전달하고 실제 유닛을 찾는 일은 전장 연결부가 맡는다.

풀을 사용하는 기능은 씬에 연결된 생성기가 이번 스폰에 필요한 구현을 전달한다. [전장 수명과 공통 코드](battle-lifetime.md)에 따라 구독과 타이머는 처음 연결한 대상에서 해제한다.

### 이관 중 작업

[시스템별 이관 상태](README.md#시스템별-이관-상태)에서 사용할 계약을 확인한다. 기존 동작 수정은 원래 파일에서 한다. 기능을 이관할 때 정의·코드·테스트·참조를 함께 옮긴다. 새 콘텐츠 파일은 처음부터 목표 경로에 둔다.

- 기존 동작으로 표현할 수 있으면 정의에 동작 ID와 수치를 지정한다. 새 스킬 동작은 `BattleSkills.Registrations`, 새 시너지 동작은 `BattleSynergies.Registrations`에 등록한다. [시너지별 폴더](../system/시너지.md#항목별-구현)에서 실행 조건과 전용 연출을 확인한다.
- 씬에 배치된 연결부는 `Battle/Bootstrap`에서 한 판의 의존성을 받는다. 전투 중 풀에서 새로 생기는 객체는 활성화 전에 [생성 시 연결](../system/infra/ObjectPool.md)을 거친다. 화면에서 구체 구현을 찾거나 전역 인스턴스를 재조회하지 않는다.

### 소유자가 헷갈릴 때

기획에서 특정 캐릭터에게 귀속한 항목을 우선한다. 예를 들어 07 게임 시스템 기획서는 심상을 소환술사마다 고유한 것으로 정의하고 §6.7에서 전용 전술 지원을 구분한다. 다른 유닛이 그 효과를 받거나, 해당 항목에 자체 밸런스 수치와 ID가 있어도 소유자는 유지된다. 아래 경로는 `Assets/Game/` 기준이다.

| 항목 | 배치 | 경계 |
|---|---|---|
| 소환술사 고유 심상 효과 | `Summoners/<소환술사>/Synergy/` | 정의·실행·전용 효과를 묶는다. 활성 단계와 적용 절차는 `Battle/Synergies/`가 맡는다. |
| 소환수 특성과 독립 시너지 | `Synergies/<항목>/` | 다른 캐릭터는 정의를 참조한다. |
| 전술 지원 | 전용은 `Summoners/<소환술사>/TacticalSupport/<항목>/`, 공용은 `TacticalSupport/<항목>/` | 선택 대기는 Rounds가 관리한다. |
| 침략자와 보스 | `Invaders/<ID_표시명>/` | 캐릭터별 설정과 전용 동작을 묶는다. 출현 계획 실행은 `Battle/Waves/`가 맡는다. |
| 전장과 웨이브 구성 | `Content/Battlefields/` | Campaign은 개방과 진행 기록을, Scenes는 씬 파일과 씬에만 필요한 연결을 관리한다. |
| 독립 상태효과와 공통 판정 | 공유 화상은 `Effects/<항목>/`, 여러 효과가 쓰는 ‘N회 적중’ 판정은 `Battle/Effects/Components/` | 하나의 스킬만 사용하는 효과는 해당 스킬 아래에 둔다. |

### 한 캐릭터를 수정할 때

예를 들어 아래는 가상의 소환술사와 전용 스킬이다. 한 캐릭터를 열면 전용 코드와 제작 자료를 함께 볼 수 있다.

```text
Game/Summoners/001_검객/
├── Definition/                    소환술사 정의, 출전 구성, 전투 유닛 에셋
├── Skills/이천일류/
│   ├── NitenSkill.asset           이 스킬에 쓰는 설정
│   ├── Domain/NitenRule.cs        타격 조건과 횟수 계산
│   ├── Application/NitenSkill.cs  시전 계약 구현
│   └── VFX/                       해당 스킬 전용 연출
├── Synergy/                       고유 심상 효과
├── TacticalSupport/               소환술사 전용 전술 지원
├── Passives/                      그 밖의 고유 패시브
├── Effects/                       이 소환술사의 여러 능력이 공유하는 전용 효과
├── Visuals/                       캐릭터 그림과 애니메이션
└── Audio/                         캐릭터 전용 음향
```

- 소환수도 `Game/Summons/<ID_표시명>/`에서 같은 기준을 쓴다. 소환술사의 소환수 풀은 각 소환수를 참조한다. 소환술사 아래로 소환수를 복사하지 않는다.
- 하나의 스킬에서만 의미가 있는 효과는 그 스킬 아래에 둔다. 특정 캐릭터에 귀속되지 않고 여러 캐릭터가 채택하거나 독립적으로 기획한 콘텐츠는 `Game/Skills/<항목>/`, `Game/Effects/<항목>/`, `Game/Synergies/<항목>/` 등에서 직접 소유한다. 현재 사용자 수만으로 전용 여부를 판단하지 않는다.
- 전용 항목이 독립하면 정의·코드·전용 자료와 테스트를 함께 옮기고 기존 참조와 등록을 갱신한다. 기존 ID와 파일별 `.meta`를 보존한다. 같은 효과의 수치만 다르면 정의로 구분한다.
- 폴더는 안정적인 ID와 한글 표시명으로 찾는다. ID가 없거나 중복된 기존 항목은 고유한 기존 이름으로 구분하고 이관 전에 식별자를 확인한다. 경로에서 ID를 읽거나 임의로 부여하지 않는다. 공유 항목도 같은 원칙을 적용한다.
- 편집 모드 테스트는 예를 들어 `Assets/Tests/Editor/Summoners/001_검객/Skills/이천일류/NitenRuleTests.cs`에 둔다. 테스트 코드가 전장 빌드에 포함되지 않게 한다.

### 시스템을 수정할 때

```text
Game/Battle/
├── Bootstrap/           씬 조립, 콘텐츠 실행 구현 등록과 해제
├── Rounds/              회차, 시도, 페이즈와 승패
│   ├── Domain/          상태와 전이 판정
│   ├── Application/     진행 순서와 공개 행동
│   ├── Infrastructure/  Unity 시간과 대기
│   └── Presentation/    카운터와 전환 표시
├── Waves/               출현과 미리보기
├── Economy/             마나 수입과 지출
├── SummonTerminal/      목록, 스캔, 잠금과 환원 요청
├── Deployment/          배치와 대기석
├── Fusion/              합성
├── Units/               유닛 상태와 공통 동작
├── Combat/              공격, 피해와 투사체
├── Skills/              시전 절차와 공통 대기 시간
├── Effects/             훅, 조건 평가, 중첩과 효과 수명
│   └── Components/      콘텐츠끼리 재사용하는 조건과 수정자 구현
├── Synergies/           활성 단계 계산과 적용 절차
├── Settlement/          결과 확정과 정산 화면
├── CameraControl/       시점, 진영 전환과 화면 비율
└── Hud/                 여러 기능을 함께 보여 주는 화면
```

기능과 콘텐츠 모두 역할이 있는 계층만 만든다. 전용 화면의 View·프리팹·UXML·USS는 해당 기능의 Presentation에 함께 둔다. 예를 들어 소환 카드 버튼은 `Battle/SummonTerminal/Presentation`이 소유한다. 시전 버튼과 스킬별 그림의 소유자는 다를 수 있다.

### 전장에 기능을 연결하는 법

[BattleBootstrap](../../../Assets/Game/Battle/Bootstrap/BattleBootstrap.cs)의 `Awake`에서 전장별 객체를 만들고 연결한다. `Start`는 소환술사와 시너지를 준비한 뒤 첫 라운드를 시작한다. 게임 규칙이 바뀌어도 이 진입점의 생성 순서를 고칠 필요가 없도록, 라운드와 소환의 처리 순서는 각각 [BattlePhaseSequence](../../../Assets/Game/Battle/Rounds/Application/BattlePhaseSequence.cs)와 [SummonedUnitSequence](../../../Assets/Game/Battle/SummonTerminal/Application/SummonedUnitSequence.cs)가 맡는다.

| 변경 내용 | 먼저 열 파일 | 변경 범위 |
|---|---|---|
| 전투 중 남은 침략자 표시 | [RemainingInvaderCountView](../../../Assets/Game/Battle/Waves/Presentation/RemainingInvaderCountView.cs) | 화면이 페이즈와 [IWaveStatus](../../../Assets/Game/Battle/Waves/Infrastructure/Contracts/IWaveStatus.cs)를 받고 표시 요소만 씬에 연결한다. |
| 기존 라운드 값을 보여 주는 화면 추가 | [RoundCounterView](../../../Assets/Game/Battle/Rounds/Presentation/RoundCounterView.cs) | 필요한 계약을 `IDependencyReceiver<T>`로 선언하고 화면을 씬에 배치한다. |
| 전투·스킬·투사체에 새 계약 제공 | [CombatComposition](../../../Assets/Game/Battle/Bootstrap/CombatComposition.cs) | 구현을 생성하고 다른 구성 요소에 제공할 계약을 지정한다. |
| 거래·경제·배치·합성 연결 변경 | [SummoningComposition](../../../Assets/Game/Battle/Bootstrap/SummoningComposition.cs) | 상태 소유자를 한 번만 만들어 참여 기능에 전달한다. |
| 페이즈·시도·웨이브 연결 변경 | [RoundComposition](../../../Assets/Game/Battle/Bootstrap/RoundComposition.cs) | 화면이 관찰하는 상태와 전투 결과를 입력하는 주체를 구분한다. |

**화면이 허용하는 행동에 맞춰 계약을 고른다.** 조회 전용 계약과 행동 계약은 같은 구현을 공유한다. 조회 때문에 별도의 상태 사본을 만들지 않는다.

| 역할 | 표시·관찰에 필요한 계약 | 행동을 실행할 때의 계약 |
|---|---|---|
| 라운드 | [IRoundStatus](../../../Assets/Game/Battle/Rounds/Application/Contracts/IRoundStatus.cs) | `IRoundFlow`의 준비와 퇴장 요청 |
| 배치 | [IDeploymentStatus](../../../Assets/Game/Battle/Deployment/Application/Contracts/IDeploymentStatus.cs) | `IDeployment`의 칸 점유 변경 |
| 소환 터미널 | [ISummonTerminalStatus](../../../Assets/Game/Battle/SummonTerminal/Application/Contracts/ISummonTerminalStatus.cs) | `ISummonTerminal`의 구매·스캔·잠금·환원 |

보유 소환수만 조회하는 효과와 화면은 [ISummonedUnitList](../../../Assets/Game/Battle/Units/Infrastructure/Contracts/ISummonedUnitList.cs)를 받는다. 판매 목록만 읽을 때는 `ISummonOffers`를 쓴다.

**받는 쪽에서 필요한 타입을 선언한다.** 일반 C# 객체는 생성자로 받는다. Unity가 만드는 컴포넌트는 [IDependencyReceiver<T>](../../../Assets/Game/Shared/IDependencyReceiver.cs)를 구현한다. `SetDependency`는 받은 참조를 보관한다. 다른 계약이 먼저 들어왔다고 가정하는 처리는 초기화 이후에 수행한다. 새 계약을 제공할 때만 기능별 조립 코드에 `Provide<T>`를 추가한다. 제공하는 타입과 받는 타입은 정확히 일치해야 한다.

[DependencyConnections](../../../Assets/Game/Battle/Bootstrap/DependencyConnections.cs)는 꺼진 자식을 포함해 씬 루트마다 한 번 연결한다. [풀](../system/infra/ObjectPool.md)은 새 객체를 만들 때 같은 연결 방식을 쓴다. 기존 객체를 다시 꺼낼 때는 스폰별 상태만 초기화한다. 같은 계약을 쓰는 새 컴포넌트를 추가했다면 [연결 시험](../../../Assets/Tests/Editor/Battle/Bootstrap/BattleConnectionTests.cs)에서 실제 씬과 프리팹의 수신 여부를 확인한다.

### 파일 배치와 코드 의존성

| 바꾸는 것 | 위치 | 사용할 수 있는 경계 |
|---|---|---|
| 모든 스킬이 따르는 시전 계약 | `Battle/Skills/Application/Contracts` | 전장이 계약을 정의한다. 공통 실행부가 특정 스킬 클래스를 참조하지 않는다. |
| 독립 스킬 불화살의 실행과 설정 | `Skills/<불화살 항목>/` | 실행부는 전장의 공개 계약을 구현한다. 고유 설정은 같은 항목에서 관리한다. |
| 공용 스킬 정의 타입과 변환기 | `Content/Skills/`와 `Content/Skills/Infrastructure` | Content가 순수 정의를 공개하고 Unity 에셋을 검증·변환한다. |
| 창술사 전용 그림과 공용 능력치 표 | `Summons/102_창술사/Visuals`와 `Content/Units/StatTables` | 공유 데이터는 한 곳만 수정한다. |
| 동일 카드 세 장에 반응하는 전술 지원 | `TacticalSupport/<항목>/` | 터미널의 판매 가능 목록을 조회하고 `Battle/Effects`의 공통 조건·수정자를 쓴다. |

**전용 코드의 물리적 위치와 논리적 의존성을 구분한다.** 개별 콘텐츠의 전장 실행 코드는 Battle의 확장 구현이다. Domain은 일반 C# 판정만 맡고 Application이 전장의 공개 조회·행동·훅 계약을 사용한다. 공유 스킬과 효과는 ID로 요청한다. 다른 콘텐츠의 내부 클래스를 직접 호출하지 않는다. 개별 에셋이 참조하는 공용 타입은 Content가 소유하며 Content와 Shared에서 Battle을 참조하지 않는다.

```text
Battle/Bootstrap → 개별 실행 구현 → Battle 기능의 공개 계약 → Content 공개 정의 → Shared
                 공통 실행부 → Battle 기능의 공개 계약
```

콘텐츠 ID는 개별 정의를 찾고, 동작 ID는 실행 구현을 고른다. 여러 정의가 같은 동작을 다른 수치로 사용할 수 있다. Bootstrap이 스킬·효과 등 계약별로 동작 ID와 구현을 등록해 공통 실행부에 주입한다. 공통 시스템 중 조립부만 구체 타입을 안다. 필수 구현이 없거나 같은 계약에서 동작 ID를 중복 등록하면 해당 항목과 키를 알리고 시작을 중단한다. 공통 팩토리에 캐릭터별 분기나 임의의 기본 효과를 추가하지 않는다.

[전용 구현 경계](assembly-boundaries.md#3-최종-참조-방향)에 따라 전용 순수 설정은 Battle.Abilities에, 전용 제작 타입과 연출은 Battle.Abilities.Unity에 둔다. 개별 설정에 고유 필드가 필요하면 해당 항목의 `Domain/`에 불변 설정값을, `Infrastructure/`에 전용 ScriptableObject와 변환 구현을 둔다. 예를 들어 이천일류의 타격 간격은 그 스킬에서 정의한다. Content는 기반 타입과 순수 정의로 변환하는 계약을 제공한다. 전용 타입이 이 계약을 구현하므로 Content가 개별 항목을 알 필요가 없다. 원본 그림·프리팹은 소유 항목에 두고 `Content/Infrastructure`의 카탈로그로 종류와 정의 ID에 따라 조회한다. 편성 화면도 전장 코드 없이 같은 초상화를 찾을 수 있다.

실행할 동작이 있는 정의는 동작 ID를 지정한다. 예를 들어 같은 처리 방식을 쓰는 특성 8종은 정의 8개와 동작 등록 1개로 구성할 수 있다. `Battle/Bootstrap/`의 등록 목록은 계약별로 동작 ID, 구현 타입, 생성 함수를 제공한다. 목록 조회에 씬 실행이나 객체 생성이 필요하지 않게 한다. Bootstrap, 탐색기와 편집 모드 테스트가 같은 목록을 읽고 중복·누락·설정 타입 불일치를 검사한다.

### 연결된 파일을 찾는 법

1. Unity에서 **Tools → 콘텐츠 탐색기**를 열고 ID나 이름을 검색한다. Project에서 파일 하나를 고른 뒤 **Assets → 콘텐츠 탐색기에서 보기**로 시작해도 된다.
2. 소환술사를 고르면 출전 구성, 정의·유닛, 심상·시너지, 설정·실행 코드, 리소스와 시험을 한 화면에서 확인할 수 있다. 소환수 목록에서 **이어 보기**로 공유 항목까지 따라간다. 코드 행의 **열기**는 해당 소스 파일을 연다.
3. 예를 들어 [창술사](../../../Assets/Game/Summons/102_창술사)에서 쓰는 [불화살](../../../Assets/Game/Skills/불화살)을 바꿀 때는 먼저 다른 사용처를 확인한다. 창술사만 달라져야 한다면 전용 설정을 분리한다. 공통 동작을 바꿀 때는 같은 키를 쓰는 정의도 함께 검증한다.
4. 같은 ID의 항목은 파일 경로와 GUID로 구별한다. ‘끊긴 연결’과 ‘비어 있는 값’을 구분해 누락된 필수 참조와 의도적으로 비워 둔 선택 필드를 따로 확인한다.

[탐색기](../../../Assets/Editor/ContentExplorer)는 제작 에셋의 참조, 소유 폴더, [전장 등록 목록](../../../Assets/Game/Battle/Bootstrap)을 읽는다. 별도 수동 매핑 없이 정보를 갱신한다. 검색 결과가 오래되었으면 **새로 고침**으로 다시 읽는다.

## 1. 게임 전체에서 누가 무엇을 소유하는가

| 영역 | 담당하는 일과 상태 | 밖으로 제공하는 것 |
|---|---|---|
| 게임 흐름 · GameFlow | 시작, 화면 전환, 출전, 한 판 종료와 복귀 순서를 조율한다. | 전장 진입 정보와 결과를 알맞은 담당자에게 전달한다. |
| 수집·육성 · Progression | 보유 소환술사, 성장·각성, 보유 전술 지원과 연구, 출격 모듈, 영구 재화를 관리한다. | 편성 가능한 소환술사와 출전 시점의 성장 효과를 제공하고 획득 보상을 반영한다. |
| 캠페인 · Campaign | 전선과 전장의 개방·선택·클리어 기록을 관리한다. | 선택한 전장과 진입 조건을 제공하고 전장 결과로 진척도를 갱신한다. |
| 출전 편성 · Formation | 소환술사 선택과 편성 조건을 담당한다. | 확정한 편성, 심상 효과와 소환수 풀을 결정하는 정보를 제공한다. |
| 전장 · Battle | 한 판의 라운드, 마나, 배치, 전투, 팀 강화, 임무 완수와 정산을 관리한다. | 한 판의 결과를 반환한다. 영구 재화와 캠페인 기록은 해당 담당자가 갱신한다. |
| 콘텐츠 · Content | 전장·유닛·스킬·시너지·전술 지원의 공용 정의 형식과 수치표를 관리한다. | 각 기능에서 사용하는 읽기 전용 설정을 제공한다. |
| 공통 기반 · Shared | 범용 자료구조와 시간·풀링 등 재사용할 도구를 제공한다. | 특정 게임 기능을 몰라도 동작하는 코드만 둔다. |

현재 구현의 중심은 Battle이다. 수집·육성, 캠페인과 편성은 기획서 `00 기획서` §2.1·§3에 근거한 목표 경계다. 이번 작업에서는 전장이 요구하는 입력과 반환할 결과를 먼저 정한다. 아직 필요한 화면이나 저장 방식이 결정되지 않은 영역은 빈 구현을 만들지 않는다.

### 한 판이 시작되고 끝나는 과정

아래 다섯 단계는 게임 전체의 목표다. 현재 출전 입력은 [BattleFormation](../../../Assets/Game/Battle/Rounds/Application/Contracts/BattleFormation.cs)에서 한 번 확정한다. 이 값은 소환술사 배치 순서와 소환 가능한 종류를 소유한다. [BattleLoadouts](../../../Assets/Game/Battle/Rounds/Infrastructure/Contracts/BattleLoadouts.cs)는 같은 편성에서 Unity 에셋을 찾는다. 화면·스킬·시너지가 서로 다른 후보 목록을 편집하면 편성을 바꿀 때 일부 시스템에 이전 소환수가 남는다.

1. GameFlow가 Campaign에서 선택한 전장, Progression의 출전 효과와 Formation의 확정 편성을 모은다.
2. **BattleStart**에 이번 판에 쓸 전장 정의, 편성, 적용할 성장 효과를 담는다. 전장 안에서 보유 목록과 육성 화면을 다시 찾아가지 않는다.
3. **BattleSession**은 한 판의 수명을 관리한다. 전장 안에서 일어나는 판단과 상태 변경은 아래 기능들이 담당한다.
4. **BattleResult**에 전장 식별자, 임무 완수 여부, 정규·엑스트라 클리어 기록, 확정 보상을 담는다. 전장 밖으로 씬 객체나 가변 유닛 목록을 전달하지 않는다.
5. GameFlow가 결과를 전달해 캠페인 기록과 획득 보상을 반영한다. 정산 화면은 확정 결과를 읽는다. 화면을 다시 열어도 보상이 중복 지급되지 않아야 한다.

현재 [씬 진입과 재시작](../system/infra/씬수명과접근.md)에서는 `BattleEntry`가 씬의 전장 설정과 소환술사 편성에서 `BattleStart`를 만든다. `BattleExit`는 확정 결과를 받아 재시작하거나 `BattleFront`로 돌아간다. 캠페인·편성 선택·성장 반영은 아직 구현 전이다.

## 2. 전장 안에서 상태를 나누는 기준

| 기능 | 변경 권한 | 협업 방식 |
|---|---|---|
| 라운드 | 회차, 페이즈, 재도전, 누적 패배와 임무 완수 | 확정된 진행 상태를 웨이브·경제·표시에 제공한다. |
| 웨이브 | 출현 계획, 예약, 남은 침략자 | 미리보기와 스폰이 같은 구성을 사용하고 종료 사실을 라운드에 전달한다. |
| 전장 경제 | 이번 판의 마나, 수입, 비용 지불과 환원 | 터미널·출격 모듈·전투 보상이 동일한 마나 변경 경로를 사용한다. |
| 소환 터미널 | 소환 목록, 판매 여부, 스캔 잠금, 배치 상한 단계 | 비용은 경제에 요청하고 현재 배치 한도를 배치 기능에 제공한다. |
| 배치 | 대기석과 전장 칸의 점유, 이동과 교환 | 유닛의 위치를 조회할 수 있게 한다. UI와 유닛은 위치를 따로 변경하지 않는다. |
| 유닛·합성 | 유닛 목록과 각 유닛의 성급, 강화, 능력치와 체력 | 합성 규칙이 생존자와 소모 대상을 정하고 유닛과 배치 담당자가 반영한다. |
| 전투 | 공격 대상과 피해 계산 | 효과가 바꿀 수치와 피해를 계산한다. 체력 갱신은 대상 유닛이 맡는다. |
| 스킬과 효과 | 시전과 대기, 효과 인스턴스와 중첩 | 개별 구현은 공개 계약에 따라 결과를 요청한다. 상태 변경은 각 시스템이 확정한다. |
| 팀 강화 | 심상 효과, 소환수 특성, 시너지 활성 단계, 이번 판에 선택한 전술 지원 | 발동 조건과 대상을 정한다. 공통 전투 효과 경로로 적용하고 해제한다. |
| 정산 | 임무 완수 시 확정 보상, 추가 성과, 최종 결과 | 라운드 기록을 받아 결과를 한 번 확정한다. 화면의 활성 여부와 독립적으로 보관한다. |

[현재 라운드 이관 범위](../system/라운드와페이즈.md)에서는 `RoundFlow`가 전장 종료 결과를 보관하고 기존 `BattleSettlementAssembler`가 화면 표시용 값으로 바꾼다. 별도 정산 기능으로 분리할 때도 승패와 보상의 확정은 한 번만 실행한다.

이 표는 변경 권한을 나타낸다. 각 행을 단일 Manager나 독립 어셈블리로 만들지 않는다. 예를 들어 합성은 자신만의 유닛 목록 없이 현재 배치와 유닛 정보를 받아 합성 결과만 계산할 수 있다.

### 소환 터미널에서 한 장을 구매할 때

구매 한 건의 순서는 `Battle/SummonTerminal/Application`에서 읽을 수 있게 한다.

1. 화면과 QA는 현재 스캔과 슬롯을 식별해 구매를 요청한다. 같은 유닛 카드도 슬롯이 다르면 별개의 제안이다. 스캔을 교체한 뒤 도착한 입력은 새 카드에 적용하지 않는다.
2. 터미널은 정비 중인지, 아직 판매 가능한지 확인한다. 경제는 지불 가능 여부를, 배치는 대기석을 확인한다. 유닛 생성에 실패할 수 있으면 확정 전에 준비하고 거절 시 준비한 자원을 돌려준다.
3. 한 행동 안에서 잔액, 유닛 명단, 칸 점유와 판매 상태를 확정한다. 그 뒤 관찰자에게 알린다. 실패한 구매는 판매 가능 목록을 바꾸거나 재스캔을 일으키지 않는다.
4. [같은 카드 세 장 조건](round-and-effect-hooks.md#5-사례-검증--소환-터미널에-같은-카드-세-장) 같은 효과는 확정된 판매 가능 목록을 읽는다. 스캔 완료와 구매로 인한 목록 변경을 구분해야 구매할 때마다 스캔 보상이 지급되는 일을 막을 수 있다.

환원할 때는 대상이 아직 명단에 있는 같은 생성 건인지 확인한다. 풀에 반환하기 전에 해당 유닛의 성급과 강화 수치로 환원액을 확정한다. 반환한 객체를 다시 읽으면 다음 생성 건의 수치가 섞일 수 있다.

## 3. 코드가 서로 연결되는 방식

**소유 기능이나 콘텐츠 안에서 규칙·절차·Unity 연결을 나눈다.** [추상화 시점](design-principles.md#추상화-시점)은 기획상 확장 가능성과 장기적인 수정·검증·유지보수 비용으로 판단한다. 분리의 이익이 크면 첫 구현부터 경계를 둔다.

| 역할 | 담당 | 참조 방향 |
|---|---|---|
| 화면과 Unity 연결 | 입력, 애니메이션, Unity 물리·시간, 씬과 에셋 참조 | 행동을 요청하고 확정된 상태를 읽는다. |
| 행동 처리 | 한 행동의 순서와 여러 기능의 협업 | 필요한 규칙과 상태 소유자를 직접 호출하고 결과를 반환한다. |
| 게임 규칙 | 상태 전이, 수치 계산, 조건 판정 | 일반 C# 값과 해당 기능의 상태를 사용한다. 화면, 씬 검색, 전역 서비스에 의존하지 않는다. |

- **직접 호출**을 사용해 성공 여부가 필요하거나 순서가 중요한 작업을 처리한다. 예를 들어 소환 시 터미널·경제·배치·유닛이 참여하는 순서를 소환 처리 코드 한 곳에서 읽을 수 있어야 한다.
- **이벤트**로 이미 완료된 사실을 알린다. 사운드나 연출 구독 순서가 게임 결과에 영향을 주면 그 순서는 행동 처리 코드에 둔다.
- **읽기 전용 상태**로 현재 값을 보여 준다. 화면은 열릴 때 현재 값을 읽고 이후 변화를 구독한다. UI와 QA가 같은 결과를 해석한다.
- **조립과 해제**는 진입점이 맡는다. 생성자나 명시적 초기화로 필요한 객체를 전달한다. 씬의 전체 서비스를 꺼내 쓰는 전역 객체를 만들지 않는다.

두 기능이 서로를 호출하게 되면 함께 처리해야 하는 행동의 주인을 먼저 정한다. 예를 들어 시너지가 배치를 읽고 유닛에 효과를 적용할 때 배치와 유닛은 시너지 구현을 참조할 필요가 없다. 공통 상태 효과 코드에 들어 있는 전장 유닛 연결부는 Battle로 옮긴다.

## 4. 데이터와 객체의 수명

| 범위 | 생성과 종료 | 보존 기준 |
|---|---|---|
| 콘텐츠 원본 | 제작 시 ScriptableObject로 작성 | 런타임에서 변하는 마나·체력·효과를 원본에 쓰지 않는다. |
| 플레이어 진행 | 게임을 다시 열어도 유지하는 대상 | 보유·육성은 Progression, 클리어 기록은 Campaign이 담당한다. 저장 매체는 각 규칙에서 분리한다. |
| 한 판 | 전장 진입 시 생성하고 결과를 반환한 뒤 해제 | 전장 재시작은 새 세션이다. 이전 판의 이벤트와 시간 예약을 이어받지 않는다. |
| 한 라운드 시도 | 정비부터 해당 시도의 종료까지 | 재도전 시 같은 판의 편성과 진행 규칙은 유지하고, 종료한 시도의 스폰과 지연 작업은 취소한다. |
| 화면·풀 객체 | 표시하거나 빌릴 때 연결하고 닫거나 반환할 때 해제 | 이전 유닛의 구독·표시·타이머를 다음 대상에 넘기지 않는다. |

씬 진입점인 `BattleBootstrap`은 설정과 편성을 읽고 한 판에 사용할 객체를 연결한다. 편성 확정 → 유닛·팀 강화 준비 → 화면 연결 → 첫 정비 순서를 관리한다. 종료 시 새 입력을 닫고 결과를 확정한 후 예약·구독·효과를 정리한다. 각 기능의 내부 규칙은 여기에 넣지 않는다.

## 5. 확장할 때 어디를 바꾸는가

| 기획 변경 | 수정할 곳 | 그대로 두어야 할 곳 |
|---|---|---|
| 기존 스킬을 쓰는 새 소환수 | 콘텐츠 정의, 편성의 소환수 풀, 표시 에셋 | 라운드와 피해 계산 |
| 새 종류의 시너지 | 발동 조건·대상·효과 정의, 필요하면 새 효과 구현 | 터미널, 편성 화면, 개별 유닛별 분기 |
| 전술 지원 연구로 전투 효과 강화 | Progression의 성장 정보 → BattleStart → 전장 내 전술 지원 효과 | 전투 도중 연구소 화면이나 저장 데이터에 직접 접근하는 코드가 필요 없어야 한다. |
| 출격 모듈로 시작 마나 증가 | 출전 효과와 전장 경제의 초기화 | 터미널 UI와 구매 판정 |
| 신규 전선 추가 | 캠페인 개방 조건과 전장 콘텐츠 | 기존 전장 세션과 정산 화면 |

## 6. 기존 구조를 어떻게 이관하는가

| 기존 구조 | 제안 |
|---|---|
| SceneSingleton, 별도 RoundCoordinator.Instance | 앱·전장·라운드 수명을 분리한다. 게임 규칙에서 전역 조회를 제거하고 시작 시 필요한 참조를 연결한다. |
| GlobalEventBus, RxValue | 완료 사실 통지와 상태 관측을 구분한다. 전장 알림은 한 판 안에서만 전달하며 구독자를 정리한다. |
| StateBase, UniTask, Timer | 상태 판정은 규칙에 둔다. Unity 대기와 프레임 처리는 연결부에서 수행한다. |
| ScriptableObject, ObjectPool, StatusEffect | 콘텐츠 제작과 객체 재사용, 공통 효과 실행을 유지한다. 전장 전용 연결은 전장 안에 둔다. |
| 전장 공용 UI 폴더, QA 도구 | 기능 전용 화면은 해당 기능과 함께 찾게 한다. 실제 행동을 시험하는 QA와 UI는 같은 요청 경로를 사용한다. |

첫 검증은 라운드 진행을 대상으로 한다. 회차와 승패 판정을 일반 C#에서 시험한 다음 전장 진입 → 정비 → 전투 → 재도전·정산을 연결한다. 화면 없이 판정을 검증할 수 있는지, 같은 상태를 여러 화면에서 일관되게 읽는지, 재시작 후 이전 판이 남지 않는지 확인한다.

## 7. 선택의 근거와 승인 범위

기존 전역 관리자 방식은 새 호출을 빠르게 붙일 수 있지만 초기화 순서와 상태 변경 경로가 여러 클래스에 흩어진다. 반대로 모든 기능에 동일한 계층과 DI 컨테이너를 강제하면 작은 변경에도 등록·탐색 과정이 늘어난다. **기능별 책임을 고정하고 필요한 곳만 분리하는 방식**은 초기에 객체 연결과 상태 이관을 직접 작성하는 비용이 든다. 대신 기능별로 소유권과 검증 범위를 추적할 수 있어 AI가 작업을 이어받기 좋다.

기능별 모듈과 계층, 한 판의 입출력과 수명, 소유자별 폴더 구조를 적용한다. 세부 이름은 [명명 규칙](naming.md)을 따른다. 컴파일 의존성과 이관 순서는 [어셈블리 경계](assembly-boundaries.md)를 따른다. 플레이 규칙 변경은 별도 결정한다.
