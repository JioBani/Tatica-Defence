# 어셈블리 경계와 이관 기준

2027-01-01 · 설계 결정 · 프로젝트 적용 전 · [전체 계획](README.md) · [폴더 구조](architecture.md#폴더-구조) · [설계 원칙](design-principles.md) · [라운드와 훅](round-and-effect-hooks.md)

## 1. 결정

**폴더는 함께 수정할 파일을 모으고, 어셈블리는 서로 알아서는 안 되는 코드를 분리한다.** 소환술사의 스킬·심상·그림은 같은 캐릭터 폴더에서 찾는다. 컴파일할 때는 실행 규칙과 Unity 코드가 서로 다른 DLL에 들어간다.

- 공통 전투 시스템은 개별 콘텐츠 타입을 모른다. 새 스킬은 소유자 폴더에서 작성하고 새 동작만 조립부에 연결한다. 수치만 달라지면 정의만 추가한다.
- 전장 상태를 바꾸는 코드는 Application을 거친다. 화면·스킬·QA가 규칙의 구현을 직접 호출하지 못하도록 참조를 차단한다.
- 회차·피해 계산 등 게임 규칙은 Unity 없이 시험할 수 있다. 기존 상속, 팩토리, 싱글톤은 보존 대상에서 제외한다. 이관 전후에 비교할 대상은 플레이 결과와 콘텐츠 연결이다.
- 시범 어셈블리 수에 상한을 두지 않는다. 첫 사용 코드와 테스트가 생길 때 경계를 만든다. 기능·캐릭터 수에 비례해 DLL을 늘리지 않는다.

## 2. 이관 전 조사와 현재 상태

Unity 6000.4.5f1, C# 9 기준이다. 개명 직후에는 직접 관리하는 asmdef·asmref가 없었고 컴파일 목록은 런타임 211개와 에디터 68개였다. [이관 전 검증](regression-baseline.md)에서 라운드 전환 테스트를 추가하고 Unity로 다시 빌드했다.

[시범 이관](pilot.md)에서 `Tatica.Battle.Values`, `Contracts`, `Domain`, `Application`, `Domain.Tests` 다섯 개를 도입했다. 정의와 소스 폴더는 GUID 기반 asmref로 연결한다. [시스템별 이관 상태](README.md#시스템별-이관-상태)에 기본 어셈블리의 임시 참조와 제거 조건을 기록한다.

| 확인한 결합 | 유지보수 문제 | 끊을 경계 |
|---|---|---|
| `Assembly-CSharp`가 DOTween, UniTask, NUnit, Newtonsoft.Json 등도 참조 | 순수 규칙에 프레임 대기나 플러그인 호출이 들어와도 컴파일됨 | 순수 어셈블리에서 엔진·패키지·플러그인 참조 제한 |
| Common의 `ActionStateHookBinder`와 `AttackHitHookBinder`가 전장 유닛 타입을 참조 | Common 전체를 분리하면 전장과 상호 의존 | 전장용 바인더를 Battle.Unity로, 일반 도구만 Shared로 |
| 이관 전 `SkillFactory`가 `FireArrowAsset`을 판별하고 시전 코드가 말풍선을 표시 | 스킬 추가가 공통 팩토리 수정으로 이어짐 | 전용 구현과 공통 실행부가 계약만 공유 |
| `WarmongerSynergyStatusEffect`가 실제 유닛 목록과 연출을 사용 | 전용 효과 판정 시험에 씬과 유닛 구현이 필요 | 읽기 전용 전투 값, 적용 요청, 연출을 분리 |

Unity 6.4의 [스크립트 소속](https://docs.unity3d.com/6000.4/Documentation/Manual/assembly-definitions-intro.html), [어셈블리 참조 제약](https://docs.unity3d.com/6000.4/Documentation/Manual/assembly-definitions-referencing.html), [참조 설정](https://docs.unity3d.com/6000.4/Documentation/Manual/class-AssemblyDefinitionImporter.html), [파일 형식](https://docs.unity3d.com/6000.4/Documentation/Manual/assembly-definition-file-format.html)을 기준으로 설계했다. 아래 구성은 실제 Unity 컴파일과 플레이 검증을 거쳐 적용한다.

## 3. 최종 참조 방향

표는 **직접 참조를 허용하는 최대 범위**다. 실제로 사용하는 대상만 명시한다. 이름 앞에는 모두 `Tatica.`를 붙인다. 표의 `Battle.`을 생략한 Values, Contracts, Domain, Application, Abilities는 같은 Battle 모듈의 어셈블리다.

| 어셈블리 | 소유하는 코드 | 참조 가능한 프로젝트 어셈블리 |
|---|---|---|
| `Shared` | 게임을 모르는 순수 도구 | 없음 |
| `Content` | 공용 ID, 불변 정의 형식과 변환 계약 | Shared |
| `Content.Unity` | 공용 ScriptableObject, 변환 기반, 그림·프리팹 카탈로그 | Content |
| `Battle.Values` | 여러 기능이 공유하는 열거형, 사건·계산 입력과 불변 결과 | Content |
| `Battle.Contracts` | 행동·조회, 훅, 시간·생성 같은 외부 동작의 인터페이스 | Values, Content |
| `Battle.Domain` | 실제 전장 상태, 판정과 계산 | Values, Content |
| `Battle.Application` | 상태 소유자 호출, 처리 순서, 행동 확정과 통지 | Domain, Contracts, Values, Content |
| `Battle.Abilities` | 전용 설정값·규칙·실행, 콘텐츠끼리 재사용하는 조건·수정자 | Contracts, Values, Content |
| `Battle.Abilities.Unity` | 전용 SO 타입·변환, 개별 스킬·캐릭터 연출 | Abilities, Contracts, Values, Content, Content.Unity |
| `Battle.Unity` | 전장 화면·입력, 물리·시간, 공통 투사체·연출 연결 | Contracts, Values, Content, Content.Unity |
| `GameFlow.Unity` | 전장 결과를 받아 재시작하거나 복귀할 씬을 연다. | Battle.Contracts, Battle.Values |
| `Bootstrap` | 씬 조립, 구현 생성·등록·해제 | 조립에 필요한 위 어셈블리 중 Domain 제외 |

`BattleStart`는 Content의 전장·소환술사 정의를 받는 진입 계약이다. `Tatica.Battle.Contracts`에 두어 `Tatica.Battle.Values`가 정의를 참조할 필요가 없다.

Shared의 실제 도구가 필요하면 해당 소비자가 직접 참조한다. Shared에서 Unity가 필요한 도구는 순수 코드와 섞지 않는다. 현재 `Game/Shared`의 `Tatica.Shared`는 엔진을 참조하지 않는다. 하위 `Infrastructure`의 `Tatica.Shared.Unity`는 Unity 연동부에서만 사용한다. 반복 작업, 드래그 입력과 트윈 연결에 필요한 `UniTask`, `UnityEngine.UI`, `DOTween.dll`은 이 어셈블리에서 명시적으로 참조한다. [공통 기반 맵](../common-architecture-map.md)에서 실제 소속을 확인한다.

**게임 런타임에서 Battle.Domain을 참조하는 곳은 Battle.Application뿐이다.** Application이 내부에서 상태 객체를 만들고 외부에 공개 계약을 반환한다. 공개 생성자와 메서드의 매개변수, 결과, 제네릭 인자에도 Domain 타입을 노출하지 않는다. Bootstrap도 Domain을 만들지 않는다. `InternalsVisibleTo`로 기본 어셈블리 전체에 예외를 열지 않는다.

### 공개 값과 행동의 소유자

| 경로 | 소속 | 다른 기능에 제공하는 것 |
|---|---|---|
| `Battle/<기능>/Domain/Contracts` | Battle.Values | 규칙도 사용하는 공개 값. 예를 들어 `RoundPhase`와 피해 계산 결과 |
| `Battle/<기능>/Application/Contracts` | Battle.Contracts | 행동·조회 인터페이스, 요청과 응답, 훅 계약 |
| `Battle/<기능>/Domain` | Battle.Domain | Application에만 제공하는 상태와 판정 |
| `Battle/<기능>/Application` | Battle.Application | 계약 구현과 진행 절차 |

이관 전에 `PhaseType`을 라운드 폴더 밖의 전장 파일 15개가 읽었다. 페이즈 열거형 `RoundPhase`는 Values에 둔다. 유닛 판정도 이 값을 사용할 수 있고 Domain에서 행동 인터페이스를 참조할 이유가 사라진다. 여러 기능이 읽는 값에 가변 객체나 Unity 참조를 포함하지 않는다.

### 다른 모듈과 도구

- GameFlow는 전장 진입·결과 계약으로 Battle을 호출한다. Formation·Progression·Campaign은 Content의 공용 정의를 사용한다. 편성 화면에서 초상화를 읽기 위해 Battle 구현을 참조하지 않는다. 새 모듈은 외부 공개 범위와 변경 권한이 갈릴 때만 위 경계를 추가한다.
- 제작 도구는 `Tatica.Editor`, QA는 `Tatica.Qa.Editor`에 둔다. 도구는 콘텐츠와 등록 정보에 필요한 참조를, QA는 플레이어와 같은 행동·조회 계약 및 필요한 Unity 연동만 갖는다. 런타임에서 이들을 참조하지 않는다.
- 테스트는 `Tatica.Battle.Domain.Tests` 등 대상에 맞는 Editor 전용 테스트 어셈블리에 둔다. 순수 규칙 테스트는 Domain과 필요한 값만, 통합 테스트는 검증 대상 계약·조립부만 참조한다. 테스트 프레임워크 의존성은 테스트 쪽에만 둔다. 편집 도구와 QA, 통합 시험은 각각 별도의 Editor 전용 어셈블리에 둔다.

## 4. 파일 배치

`asmdef`는 어셈블리 정의와 참조 방향을, `asmref`는 해당 폴더의 코드가 들어갈 어셈블리를 지정한다. 가장 가까운 상위 정의 또는 참조가 적용된다. `Assets/Game/Assemblies/<전체 어셈블리명>/<전체 어셈블리명>.asmdef`에 정의를 하나씩 두고 이 폴더에는 구현 파일을 넣지 않는다. 아래 화살표는 asmref로 지정하는 소속을 뜻한다.

```text
Assets/Game/
├── Assemblies/
│   ├── Tatica.Battle.Domain/Tatica.Battle.Domain.asmdef
│   └── … 실제 코드가 생긴 어셈블리만
├── Battle/
│   ├── Bootstrap/                    → Bootstrap
│   ├── Rounds/
│   │   ├── Domain/                   → Battle.Domain
│   │   │   ├── Contracts/            → Battle.Values
│   │   │   └── RoundProgress.cs
│   │   ├── Application/              → Battle.Application
│   │   │   └── Contracts/            → Battle.Contracts
│   │   ├── Infrastructure/           → Battle.Unity
│   │   └── Presentation/             → Battle.Unity
│   ├── Waves/Domain/                 → Battle.Domain
│   └── Effects/Components/           → Battle.Abilities
├── Content/                          → Content
│   └── Skills/Infrastructure/        → Content.Unity
├── Summoners/                        → Battle.Abilities
│   └── 001_검객/Skills/이천일류/
│       ├── Domain/                   상위 소속 상속
│       ├── Application/              상위 소속 상속
│       ├── Infrastructure/           → Battle.Abilities.Unity
│       └── Presentation/             → Battle.Abilities.Unity
└── Skills/                           → Battle.Abilities
```

- 개별 콘텐츠 루트인 `Summoners`, `Summons`, `Invaders`, `Skills`, `Effects`, `Synergies`, `TacticalSupport`는 순수 실행 코드를 기본값으로 삼는다. 해당 루트에 이관된 코드만 있을 때 공용 asmref 하나를 둔다. Unity 코드가 있는 하위 폴더만 다시 지정한다. 에셋만 있는 폴더에는 asmref가 필요 없다.
- 공용 정의의 Infrastructure는 Content.Unity, 전용 설정의 Infrastructure는 Battle.Abilities.Unity다. 파일을 찾는 위치와 어셈블리 경계가 달라도 [네임스페이스는 소유 경로](naming.md#파일과-네임스페이스)를 따른다.
- 기본 어셈블리 타입을 상속하는 코드에는 루트 asmref를 적용할 수 없다. 이관된 하위 폴더부터 소속을 지정한다. 루트 전체가 준비되면 같은 대상을 가리키는 중복 asmref를 없앤다. Editor 및 테스트 코드는 전용 루트에 둔다.

## 5. 설정과 전환 규칙

| 구분 | 최종 설정 |
|---|---|
| 순수 어셈블리 | `noEngineReferences=true`, `overrideReferences=true`, `precompiledReferences=[]`. `references`에는 표에서 실제 필요한 순수 어셈블리만 추가 |
| Unity 연동 | 엔진 참조 허용. UniTask 등 패키지와 DOTween 등 플러그인은 사용처에만 명시. 테스트·에디터 의존성 제외 |
| Editor·QA·테스트 | Editor 플랫폼 전용. 테스트 어셈블리는 Unity Test Framework가 발견하도록 분리 |
| 순수 규칙 테스트 | `Tatica.Battle.Domain.Tests`도 `noEngineReferences=true`로 둔다. Domain, Values, 두 TestRunner 어셈블리와 NUnit만 명시한다. 실제 Unity 객체가 필요한 검증은 통합 시험으로 분리한다. |
| 프로젝트 공통 | `autoReferenced=false`가 기본. asmref의 `reference`와 asmdef의 `references`는 대상 asmdef의 `.meta` GUID를 `GUID:<값>`으로 지정 |

`noEngineReferences`는 엔진 참조만 제어한다. `overrideReferences`와 빈 사전 컴파일 목록으로 플러그인 DLL을 제외한다. UniTask 같은 asmdef 패키지는 별도의 `references`에서 제외한다.

시범 이관의 첫 컴파일에서는 순수 규칙 테스트에 엔진 참조를 허용하자 Unity가 `UnityEditor.UI`와 `UnityEngine.UI`를 추가했다. 해당 참조를 차단한 뒤에도 편집 모드 시험 604건이 모두 발견됐다. [어셈블리 검사](../../../Assets/Tests/Editor/AssemblyBoundaryTests.cs)는 에디터와 테스트 제외 플레이어 양쪽의 소스 소속과 참조, 공개 API의 Domain 구현 노출, 컴파일된 순수 코드의 참조 및 설정을 확인한다.

기본 어셈블리에 남은 연결부를 위해 임시로 열었던 자동 참조는 전장 조립 단계에서 모두 껐다. 프로젝트 내 17개 어셈블리가 필요한 의존성을 명시한다. 새 코드를 추가하면 소속 폴더의 asmref가 올바른지 확인한다.

| 실제 코드 위치 | 소속 어셈블리 |
|---|---|
| `Assets/Game/Battle/<기능>/Infrastructure`, `Presentation` | `Tatica.Battle.Unity` |
| `Assets/Game/Battle/Bootstrap` | `Tatica.Bootstrap` |
| `Assets/Game/GameFlow` | `Tatica.GameFlow.Unity` |
| `Assets/Editor` | `Tatica.Editor` |
| `Assets/QA/Editor` | `Tatica.Qa.Editor` |
| `Assets/Tests/Editor` | `Tatica.Tests.Editor`. 하위 순수 규칙 시험은 `Tatica.Battle.Domain.Tests` |

같은 기능 안에서도 규칙과 Unity 연결부의 소속이 다르다. 새 기능 폴더에 코드를 넣을 때는 기존 기능의 같은 계층에서 asmref 대상을 확인한다. [경계 검사](../../../Assets/Tests/Editor/FeatureBoundaryTests.cs)로 기능 간에 내부 구현을 직접 사용하는지도 확인한다.

## 6. 콘텐츠를 추가하는 경로

### 불화살

성급표와 스킬을 이관하면서 `Tatica.Content`, `Tatica.Content.Unity`, `Tatica.Shared.Unity`, `Tatica.Battle.Abilities`, `Tatica.Battle.Abilities.Unity`, `Tatica.Bootstrap`을 추가했다. `Game/Skills`는 Abilities를 기본으로 하고 하위 Infrastructure와 Presentation은 Abilities.Unity를 참조한다. [직렬화 딕셔너리](../../../Assets/Game/Shared/Infrastructure/SerializableDictionary.cs)는 Shared.Unity에, 편집기 드로어는 `Assets/Editor/Shared/`에 둔다.

[불화살의 제작·실행 경로](../system/스킬.md)는 다음 경계로 나눈다.

1. 전용 SO는 해당 스킬의 Infrastructure에서 불변 설정으로 변환한다. 공용 Content는 전용 타입을 가져오지 않는다.
2. 스킬은 공개 조회에서 시전자와 목표의 값을 받아 발사 요청을 만든다. Unity 객체를 보관하지 않는다. Application이 진행을 조율하고 Battle.Unity가 실제 투사체와 충돌을 처리한다.
3. 적중 입력은 계약으로 들어온다. 전투 시스템이 확정한 결과로 연출을 표시한다. 스킬 전용 연출은 Battle.Abilities.Unity가 담당한다.
4. Bootstrap의 같은 동작 등록 목록을 전장, 탐색기와 누락 검사에서 사용한다. 구현이 같은 불화살 변형은 설정만 추가한다. 새로운 행동만 구현과 등록을 추가한다.

### 상점에 같은 카드가 세 장인 동안 공격력 증가

터미널은 판매 가능 목록과 변경 사실을 공개한다. 지원의 조건은 Battle.Abilities에서 목록을 읽고, 공격력 수정자 적용·해제를 요청한다. 구매로 조건이 깨지면 같은 출처의 수정자만 해제한다. 공통 터미널과 유닛은 이 지원의 동작 ID나 구현 타입을 모른다.

### 계산에 개입하는 훅

여러 콘텐츠가 조합하는 ‘N회 적중’ 같은 부품은 `Battle/Effects/Components`에 두고 Battle.Abilities로 컴파일한다. 공통 시스템의 효과 수명·중첩·적용 판정은 Battle.Domain이 소유한다. 둘을 연결하는 순서는 다음과 같다.

```text
Application → Domain에서 기본 결과 계산
            → 등록된 훅에 불변 값 전달, 수정값과 소모 예정 수집
            → Domain이 최종 결과와 상태 변경 가능 여부 판정
            → 성공 시 상태와 소모를 함께 반영하고 통지
```

Domain은 훅의 구체 타입이나 호출 인터페이스를 직접 참조하지 않는다. 다운 방지 등 중간값이 필요한 단계는 결과를 Values로 넘긴다. 판정 순서와 소모 규칙은 [라운드와 효과 훅](round-and-effect-hooks.md)을 따른다.

## 7. 컴파일러가 막지 못하는 규칙

| 도입 시점 | 검사 | 위반 예시 |
|---|---|---|
| 첫 asmdef부터 | 경로에서 예상 소속을 계산하고 실제 에디터·플레이어 소스 목록과 대조한다. 허용 목록, 플러그인 참조와 자동 참조 예외도 확인한다. | asmref가 빠져 기본 어셈블리에 포함된 규칙, Content에 섞인 Unity 연동 |
| 같은 DLL에 두 번째 기능 또는 콘텐츠가 들어오기 전 | 파일과 네임스페이스를 대조하고 상속·필드·서명·제네릭 인자·본문의 다른 기능 타입 사용을 검사한다. | Waves에서 Rounds의 내부 판정 호출, 한 스킬이 다른 스킬의 내부 구현 생성 |
| 첫 전용 동작부터 | 정의별 동작 키, 중복 등록, 미등록 구현, 설정 형식과 역참조를 검사한다. | 임의 기본 효과로 대체, 공용 시스템에서 특정 소환술사 ID에 따라 분기 |

소속 검사는 실제 asmref가 있는 폴더만 순회하면 누락을 찾지 못한다. 이관 대상 폴더의 파일 목록을 먼저 만들고 [CompilationPipeline.GetAssemblies](https://docs.unity3d.com/6000.4/Documentation/ScriptReference/Compilation.CompilationPipeline.GetAssemblies.html)의 [sourceFiles와 참조 목록](https://docs.unity3d.com/6000.4/Documentation/ScriptReference/Compilation.Assembly.html)을 대조한다. 경로와 예상·실제 소속을 함께 보고한다.

같은 DLL에서 `internal`은 기능 경계를 보호하지 않는다. 다른 기능은 공개 값과 행동을 통해서만 사용한다. Battle.Abilities 안에서도 개별 Domain이 행동 인터페이스를 호출하거나 한 항목이 다른 항목을 직접 참조하지 않게 검사한다. 문자열·리플렉션·인라인된 상수와 ID 분기는 정적 검사에서 빠질 수 있으므로 실제 등록과 코드 리뷰로 확인한다.

## 8. 라운드 시범 이관

처음으로 교체할 범위는 **정비 진입 시 회차와 재도전 처리**다. 내부 구현을 교체하되 관측되는 게임 동작 변경은 별도 결정한다.

### 페이즈 원본과 통지 순서

시범 이관에서는 [RoundCoordinator](../../../Assets/Game/Battle/Rounds/Infrastructure/Contracts/RoundCoordinator.cs)가 배열 위치 1부터 조회했다. [Phase 6](../system/라운드와페이즈.md)에서 회차와 배열 위치를 분리하고 아래 표의 페이즈 전환 단계로 진행했다. [전장 설정](../../../Assets/Game/Content/Battlefields/Battlefield.asset)의 기존 `roundIndex` 필드는 진행 상태로 사용하지 않는다.

| 단계 | 상태 원본 | 수행할 작업 |
|---|---|---|
| 회귀 기준 확보 | 기존 컴포넌트와 StateBase | 첫 정비·재도전·승패·퇴장의 입력과 관측 순서를 고정한다. |
| 순수 규칙 작성 | 실행 중인 게임은 기존 코드만 사용 | Domain에서 회차·재도전·패배 판정을 새로 작성한다. 독립된 테스트로 기존 기록과 비교한다. |
| 첫 실사용 전환 | 옮긴 회차·재도전 상태는 Domain, 현재 페이즈는 아직 StateBase | Application이 새 규칙을 호출한다. Unity 연결부는 공개 계약으로 요청하고 읽기 전용 결과를 표시한다. 기존 회차 변경 경로는 같은 작업에서 제거한다. |
| 페이즈 전환 | 페이즈까지 Domain | 기존 Exit는 이전 페이즈, Enter는 새 페이즈를 읽도록 연결한다. StateBase에 독립적인 전이 권한이나 상태 복사본을 남기지 않는다. |

동일 상태를 두 경로에서 함께 갱신하지 않는다. 회차 확정, 정비 수입, 웨이브 미리보기의 순서와 횟수를 확인한다. 통지 중 요청을 대기열로 미루거나 동시 승패 우선순위를 정하는 작업은 시범과 분리한다.

### 진행 순서

1. `Tatica.Battle.Domain`과 전용 편집 모드 테스트를 함께 만든다. 규칙에 필요한 정규 라운드 수와 엑스트라 활성 여부는 값으로 받는다. `BattlefieldAsset`, `RxValue`, `GlobalEventBus`와 UniTask는 순수 코드에 포함하지 않는다.
2. 첫 공개 값인 `RoundPhase`를 Values에 두고 이전 `PhaseType`의 숫자와 순서, `showState` 직렬화와 사용처를 대조했다. 이후 [유닛 행동 이관](units-and-combat.md)으로 마지막 상태 머신 상속을 제거했다.
3. 실제 요청 경로가 생길 때 Contracts와 Application을 만들고, 기존 씬 연결부에서 조립한다. 기존 MonoBehaviour의 이름과 GUID는 유지한다. 이 단계에 사용하지 않는 계약과 빈 조립 코드는 만들지 않는다.
4. 테스트와 실제 동작을 확인한 뒤 다음 기능으로 확대한다. 콘텐츠 경계는 실제 스킬 하나와 전용 설정·연출을 이관할 때 추가한다. 테스트·QA·조립부까지 명시 참조로 전환한 뒤 기본 어셈블리에 의존하는 임시 연결을 제거한다.

## 9. 검증 기준

- **이관 전** [Unity 편집 모드 전체 실행과 전장 기록](regression-baseline.md)을 비교 기준으로 삼는다. 개명 단계의 Unity 외부 부분 실행은 216건 중 215건 통과, `DamageCalculatorTests.Floor_TruncatesDecimal`은 기대 67에 실제 66이었다. 같은 테스트는 Unity에서 통과했다. 두 환경의 실패 목록을 섞지 않는다.
- **컴파일** 에디터와 대상 플랫폼에서 정상 참조는 통과한다. 격리된 시험에서 Domain의 UnityEngine·UniTask·DOTween·Contracts 사용, 화면·스킬의 Domain 직접 접근, 공통 시스템의 개별 스킬 생성을 각각 시도해 의도한 참조 오류로 실패하는지 확인한다.
- **소속과 테스트** §7의 해당 검사를 통과하고 기존 테스트가 누락되지 않는다. 실행 어셈블리가 바뀌면 이전·이후의 테스트 ID를 대응시킨다. 기존 실패와 신규 회귀를 구분한다.
- **연결과 동작** GUID, 직렬화 값, UnityEvent 대상과 실제 호출을 대조한다. 최초 정비, 일반 승리, 재도전, 누적 패배, 마지막 정규 라운드, 엑스트라 진입·패배·퇴장마다 Exit·Enter에서 읽는 페이즈와 회차, 패배 횟수와 통지 순서를 비교한다.
- **유지보수 비용** 소환술사의 수치만 바꾸는 경우, 스킬 코드 변경, 라운드 규칙 변경, 화면 변경을 구분한다. 같은 환경에서 다시 컴파일되는 어셈블리와 반복 측정 시간의 중앙값을 비교한다. 전투 중 할당량과 프레임 시간도 확인한다.

## 10. 경계를 늘리거나 합치는 판단

캐릭터마다 DLL을 만들면 참조와 설정 관리 비용이 커진다. 반대로 게임 전체를 한 DLL에 넣으면 화면에서 상태를 변경하거나 개별 스킬을 공통 시스템이 직접 아는 문제를 컴파일러가 잡지 못한다. 그래서 구현을 숨겨야 하는 지점을 우선 분리한다.

공개 값과 행동을 합치면 Domain이 행동 계약을 참조할 수 있고, 전용 설정을 Content에 합치면 공통 코드에서 다시 개별 타입 분기가 가능해진다. 이 두 경계는 초기 설정 비용을 감수한다. 추가 분리는 같은 DLL의 위반이 반복되거나 실제 재컴파일 비용이 클 때 검토한다. 항상 함께 바뀌고 격리 효과가 없는 경계는 합칠 수 있다. 새 기능마다 구조를 복제하지 않는다.
