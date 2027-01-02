# C# 명명 규칙과 기획 용어

직접 관리하는 기존·신규 코드 전체에 적용 · [폴더 구조](architecture.md#폴더-구조) · [코드 컨벤션](../../code%20convention/code%20convention.md) · [개발 기준](README.md)

**기획 용어로 대상을 정하고, 맡은 책임으로 이름을 완성한다.** 같은 개념은 코드·테스트·QA에서 같은 단어를 쓴다. 새 기획 용어를 도입할 때는 아래 대표 용어 표를 먼저 확인하고 새로 정한 표기를 같은 변경에 기록한다. 이름을 정하기 전에 [폴더 구조](architecture.md#소유자가-헷갈릴-때)에서 소유자를 확인한다. 기존 타입도 같은 규칙으로 정리한다.

## 대표 용어

| 기획 개념 | 이관 전 이름 | 표준 이름 | 구분 |
|---|---|---|---|
| 소환술사와 소환수 | Summoner, Defender | Summoner, SummonedUnit | 소환수 콘텐츠 폴더는 `Summons`, 소환 행동은 `Summon`이다. |
| 침략자 | Aggressor | Invader | 공격을 수행하는 역할은 `Attacker`다. |
| 소환 터미널 | Market, Shop | SummonTerminal | 마나 수입과 지불은 `Economy`가 담당한다. |
| 소환 목록의 항목과 표시 | MarketDefenderSlot, DefenderSlot | SummonOffer, SummonOfferView | 구매 가능 상태와 화면을 구분한다. |
| 소환·스캔·배치 상한 증가 | BuyDefender, Reroll, LevelUp | TrySummon, TryScan, TryIncreaseDeploymentLimit | 거절 가능한 플레이어 요청이다. |
| 환원 | DefenderSellZone, Sell | RefundDropZone, TryRefund | 소환수를 반납하고 마나를 돌려받는다. |
| 전장 배치 칸 | DefenderSideSell | DeploymentCell | 점유와 교환을 담당한다. |
| 침략자 측 칸 | AggressorSideSell, GetEmptySell | InvaderCell, FindEmptyCell | 빈 칸이 없을 수 있다. |
| 대기석 | WaitingArea, WaitingAreaReferences | BenchSlot, DeploymentCoordinator | 대기석과 전장 칸은 같은 점유표를 쓴다. |
| 배치 영역 | WaitingArea, BattleArea | Placement.Bench, Placement.Battlefield | QA 값도 `Bench`와 `Battlefield`를 쓴다. |
| 웨이브 미리보기 | RoundInfoViewer | NextWaveView | 화면이 읽는 구성은 `WavePlan`이다. |
| 라운드 단계 | PhaseType | RoundPhase | 유닛 행동 상태와 구별한다. |
| 출전 구성 | UnitLoadOutData, SummonerLoadOutData | UnitLoadoutAsset, SummonerLoadoutAsset | 제작 원본이다. 순수 값은 `UnitLoadout`, `SummonerLoadout`이다. |
| 개별 능력치 | UnitStats.cs 안의 UnitStat | UnitStat.cs | 능력치 묶음은 `UnitStatSheet`다. |
| 심상 효과와 소환수 특성 | SummonerEffect, SummonTrait | SummonerSynergy, SummonTrait | 심상은 소환술사 전용이다. 두 종류 모두 시너지 활성 규칙을 쓴다. |

## 파일과 네임스페이스

- C#은 영어로 작성한다. 파일명은 주 타입과 대소문자까지 맞춘다. 제네릭 타입은 형식 매개변수를 제외한다. 독립적으로 사용하는 최상위 타입과 Unity가 직접 참조하는 타입은 각각 별도 파일을 쓴다. 한 구현에만 필요한 비공개 보조 타입은 해당 타입 안에 둘 수 있다.
- 시스템은 `Assets/Game/`를 `Tatica.`로 바꾸고 소유 기능과 계층을 잇는다. 예를 들어 `Battle/Rounds/Domain/RoundProgress.cs`의 네임스페이스는 `Tatica.Battle.Rounds.Domain`이다. `Application/Contracts`는 `Application.Contracts`로 쓴다.
- 캐릭터와 독립 콘텐츠는 항목별로 고정된 영문 이름을 쓴다. 기존 코드의 같은 항목에 쓰인 이름을 먼저 찾는다. 처음 정할 때 같은 상위 범위의 중복을 확인하고, 동명이면 기획상 구분되는 속성을 덧붙인다. 숫자 ID와 한글 표시명은 폴더에 남긴다. 표시명이 달라져도 코드 이름을 자동 변경하지 않는다.
- 예를 들어 가상의 `Summoners/001_검객/Skills/이천일류/Application/NitenSkill.cs`는 `Tatica.Summoners.Swordsman.Skills.Niten.Application`을 쓴다. 여러 소환수가 쓰는 불화살은 `Tatica.Skills.FireArrow.Application`에 둔다.
- 편집 도구는 `Tatica.Editor`, QA는 `Tatica.Qa`, 편집 모드 테스트는 `Tatica.Tests.Editor` 뒤에 각 루트 아래 경로를 잇는다. 테스트는 대상의 영문 이름을 재사용한다. 예를 들어 `Tests/Editor/Battle/Rounds/RoundProgressTests.cs`는 `Tatica.Tests.Editor.Battle.Rounds`다.

## 타입의 역할

먼저 `RoundProgress`, `BattleSession`, `ManaBalance`처럼 상태나 개념 자체를 이름으로 쓴다. 처리 방식이 역할을 구분할 때 아래 단어를 붙인다. 접미사를 채우기 위해 클래스를 추가하지 않는다.

| 역할 | 이름 | 판단 기준과 예시 |
|---|---|---|
| 판정·계산 | `Rule`, `Calculator` | 조건이나 전이 판정은 `RoundTransitionRule`, 수치 계산은 `DamageCalculator` |
| 진행 조율 | `Coordinator` | 여러 기능의 공개 행동을 정해진 순서로 호출하는 `RoundCoordinator` |
| 화면·Unity 연결 | `View`, `Binder`, `Bootstrap` | 표시와 입력은 `RoundCounterView`, 구독 연결과 해제는 `AttackHitHookBinder`, 씬 조립은 `BattleBootstrap` |
| 생성·등록·조회 | `Factory`, `Registry`, `Catalog` | 객체 생성은 `SynergyFactory`, 동작 등록과 탐색은 `SkillRegistry`, 읽기 전용 자료 조회는 `PortraitCatalog` |
| 제작 원본·정의·실행 상태 | `Asset`, `Definition`, `Instance` | `SkillAsset`은 ScriptableObject, `SkillDefinition`은 불변 정의, `EffectInstance`는 실행 중인 효과 한 건 |
| 훅과 전용 행동 | `Condition`, `Modifier`, `Reaction`, `Skill` | 지속 조건은 `MatchingOffersCondition`, 계산 개입은 `ScanCostModifier`, 확정 사건 반응은 `HitReaction`, 전용 시전 구현은 `NitenSkill` |
| 결과·시점별 값 | `Result`, `Snapshot` | 종료 결과는 `BattleResult`, 조회 시점의 불변 상태는 `BattleSnapshot` |
| 기존 패턴에 맞춘 입력 제어·요청 처리 | `Controller`, `Handler` | 연속 입력으로 대상을 제어하는 `CameraController`, 한 종류의 요청을 받는 `SummonRequestHandler` |

`Manager`, `Service`, `Helper`, `Utils`, `Data`로 끝나는 프로젝트 타입명은 기존·신규 모두 금지한다. [TypeNamingTests](../../../Assets/Tests/Editor/TypeNamingTests.cs)가 제네릭과 중첩 타입을 포함해 검사한다. Unity가 생성한 스크립트 목록과 외부 라이브러리 타입은 검사 대상에서 제외한다. `Dto`는 외부 전송 형식이 내부 모델과 실제로 다를 때만 쓴다. Unity와 외부 라이브러리가 지정한 이름은 해당 계약을 따른다.

## 멤버와 동작

| 대상 | 규칙 | 예시 |
|---|---|---|
| 타입·메서드·속성·이벤트·열거값·상수 | PascalCase, 인터페이스는 I로 시작 | `IRoundClock`, `RoundNumber`, `MaxAttempts` |
| 비공개 런타임 필드(상수 제외) | 언더스코어와 camelCase. 정적·읽기 전용도 동일 | `_attemptId`, `_clock` |
| Unity 직렬화 필드 | private과 직렬화 특성을 사용하고 camelCase로 표기 | `[SerializeField] private int maxAttempts;` |
| 매개변수·지역 변수 | camelCase | `targetId`, `damageMultiplier` |
| 약어·단위 | 약어를 단어처럼 쓰고 수치 단위를 표시 | `UnitId`, `HudView`, `QaDispatch`, `durationSeconds`, `chancePercent` |
| 참·거짓 | 긍정형 질문 | `IsLocked`, `HasTarget`, `CanStartCombat` |
| 순번과 식별자 | Number는 1부터, Index는 0부터, Id는 식별용 | `RoundNumber`, `AttemptNumber`, `DefinitionIndex`, `AttemptId` |
| 테스트 | `<대상>Tests.cs`와 `동작_조건_기대결과` | `RoundProgressTests.cs`, `TryStartCombat_AwaitingChoice_RejectsRequest` |

- `Get`은 값이 있어야 하는 조회, `Find`는 없으면 null을 반환하는 조회다. `TryGet`은 bool과 out 값으로 성공 여부를 전달한다. `Can`과 `Preview`는 상태·횟수·난수를 소비하지 않는다.
- 행동은 동사로 시작한다. `Try`는 bool을 반환한다. 플레이어에게 거절 이유가 필요하면 `TrySummon(offerId, out failure)`처럼 사유도 돌려준다. 결과 객체를 반환하는 행동은 `ResolveHit`처럼 이름을 정한다. 비동기 완료를 기다리는 메서드에는 `Async`를 붙인다. Unity 메시지와 외부 계약 이름은 유지한다.
- **사건은 사실, 구독 메서드는 반응**이다. 예를 들어 `RoundStarted`는 회차 첫 시도에만, `AttemptStarted`는 재도전을 포함한 매 시도에 발생한다. 구독 메서드는 `HandleAttemptStarted`로 쓴다. `OnEnable` 같은 Unity 메시지와 구분한다. `CombatStarting`처럼 확정 전 개입은 [훅 설계](round-and-effect-hooks.md)의 시점 이름을 유지한다.
- `EffectDefinitionId`는 어떤 효과인지, `EffectInstanceId`는 어느 실행 건인지, `ApplicationId`는 어느 대상에 적용한 건인지 나타낸다. 동작 구현을 찾는 키는 [조립 규칙](architecture.md#파일-배치와-코드-의존성)을 따른다.

## 정적 조사와 이관 검증

1. 정의와 사용처를 찾아 의미를 확인한다. 같은 단어라도 동작이 다르면 이름을 구분한다. 예전 파일명을 찾을 때는 [이관 당시의 개명표](migration-log.md#개명-결과와-후속-책임-분리)를 참고한다.
2. 스크립트와 프리팹의 `.meta`와 GUID를 유지한다. 직렬화 필드, 타입명 문자열, UnityEvent, 에셋 생성 메뉴, 에디터 도구, 풀 키도 대조한다.
3. QA에 노출되는 이름은 [명세와 호출 경로](../../../Assets/QA/README.md)를 함께 검사한다. 컴파일 후 씬·프리팹 로드와 영향받은 행동을 확인한다.
4. 현행 문서와 탐색 경로를 고친다. 과거 기록에는 당시 표기를 남긴다.

## 전장 QA 명칭 이관

기존 자동화 시나리오를 다시 쓸 때 [QA 명세](../../../Assets/QA/README.md)와 대조한다. 아래 왼쪽 열은 이관 전 입력과 응답을 해석하기 위한 기록이다.

| 이관 전 | 현재 |
|---|---|
| `aggressorDied`, `defenderDowned` | `invaderDied`, `summonedUnitDowned` |
| `defenders`, `aggressors` | `summonedUnits`, `invaders` |
| kind의 `defender`, `aggressor` | `summonedUnit`, `invader` |
| faction의 `Aggressor` | `Invader` |
| `BattleArea`, `WaitingArea` | `Battlefield`, `Bench` |
| `ForceSpawnAggressor` | `ForceSpawnInvader` (미구현) |
