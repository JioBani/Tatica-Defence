# 1차 리팩토링 이관 기록

2027-01-02에 마친 1차 이관의 조사·구현 기록이다. 이전 문서의 ‘다음 단계’와 ‘남은 작업’은 당시 판단을 보존한 것이다. 새 작업은 [프로젝트 개발 기준](README.md)과 [현재 기능별 인덱스](../index.md)를 따른다.

[당시 검증 결과](integration-results.md) · [후속 2차 리팩토링](second-pass.md) · [이관 경로 사례](folder-layout.md) · [당시 폴더 미리보기](folder-preview.html)

## 범위와 기준

- **게임 전체** — 전장 진입부터 종료까지의 흐름, 씬 간 상태, 전장 내부 시스템, 공통 코드, 데이터와 콘텐츠 제작, UI, 에디터와 QA를 함께 설계한다. 미구현 기능은 필요한 경계까지만 다룬다.
- **용어와 이름** — 기획 개념과 실제 책임을 대조한다. 파일·타입·폴더·네임스페이스와 관련 멤버, 프리팹, 테스트, QA 명세, 현행 문서까지 추적한다. 이름이 같아도 역할이 다르면 분리하고 같은 개념은 같은 이름을 쓴다.
- **기능 보존** — 기획과 일치하는 플레이 경험과 사용자가 작성한 데이터를 보존한다. 기획과 구현이 다르면 차이와 추천안을 기록하고, 동작 변경만 별도로 승인받는다.
- **AI 개발 표준** — 기존 [문서 인덱스](../index.md)를 진입점으로 삼는다. 새 기능의 위치, 상태 변경 권한, 호출 경로와 검증 방법을 기록한다. 결정 이유를 남겨 다음 작업자가 맥락에 맞게 적용할 수 있게 한다.

## 시스템별 이관 상태

기능을 수정할 때 [파일 배치 기준](architecture.md#폴더-구조)과 [참조 방향](assembly-boundaries.md#3-최종-참조-방향)을 먼저 확인한다. 아래 표는 기능을 따라가는 출발점이다. 검증 결과는 변경 묶음별로 구분한다.

| 기능 | 상태·규칙 소유자 | 연결 경로 |
|---|---|---|
| [씬 진입과 복귀](../system/infra/씬수명과접근.md) | `BattleStart`로 편성과 전장 정의를 확정하고 `BattleResult`로 한 판을 끝낸다. | `BattleEntry` → `BattleBootstrap` → `IBattleExit`와 GameFlow |
| [라운드](../system/라운드와페이즈.md)와 [웨이브](../system/침략자.md) | `RoundProgress`가 회차·시도·패배와 페이즈를 소유한다. | `RoundFlow`, `RoundCoordinator`, `WaveSpawner` |
| [유닛·전투](units-and-combat.md) | 행동 상태, 능력치·체력, 피해 계산과 투사체 수명을 분리한다. | `UnitFlowFactory`와 [풀의 최초 연결](../system/infra/ObjectPool.md) |
| [소환·경제](../system/소환터미널.md) | `SummonTerminalFlow`가 거래를 확정하고 `BattleEconomy`가 잔액을 관리한다. | UI와 QA가 같은 행동 계약을 사용한다. |
| [배치](../system/배치드롭존.md)·[합성](../system/합성.md) | `DeploymentBoard`가 칸 점유를 관리한다. | `DeploymentFlow`와 `FusionFlow`가 이동·교환·승급·강화를 조율한다. |
| [스킬](../system/스킬.md)·[시너지](../system/시너지.md) | 스폰별 시전 수명은 `SkillCaster`, 단계와 적용 대상은 `SynergySession`이 맡는다. | `BattleSkills`와 `BattleSynergies`에서 동작 ID를 등록한다. |
| [효과 대기열](../system/infra/StatusEffect.md) | 적중과 행동 전이에 반응한다. | 전투 시도와 대상의 생성 건을 확인한 뒤 파생 행동을 순서대로 실행한다. |
| [전장 HUD](../system/전투UI.md) | 기능별 Presentation에서 상태를 읽는다. | 공통 큐는 `Hud/Presentation/Contracts`, [사건 통지](../system/infra/EventBus.md)는 전장마다 연결한다. |
| [공통 도구와 콘텐츠](../common-architecture-map.md) | 순수 정의와 공통 도구는 Content와 Shared, 각 Unity 연결부는 하위 Infrastructure에 둔다. | 소환수 32종과 소환술사 4명·테스트용 소환술사, 침략자 공뇽은 각각 소유자별 폴더에 둔다. |

## 단계와 완료 기준

| 단계 | 결과와 확인 방법 |
|---|---|
| 0. 현황 진단 · 완료 | [구조 진단](audit.md), [용어와 이름 이관표](naming.md)를 작성했다. 설계를 위한 정적 조사와 이후 실행 검증 항목을 구분했다. |
| 1. 목표 구조 · 설계 완료 | 기능별 모듈과 계층, 라운드와 효과 훅의 처리 원칙을 정하고 독립 리뷰를 반영했다. 개별 플레이 규칙은 별도 결정 대상으로 남겼다. |
| 2. 개발 기준 · 설계 완료 | 폴더 배치, [명명 규칙](naming.md), [코드 컨벤션](../../code%20convention/code%20convention.md), [어셈블리 경계](assembly-boundaries.md)와 [작업·검증 절차](development-standard.md)를 정했다. |
| 3. 회귀 기준 · 기록 완료 | [개명 전후 시험 결과와 대표 전장 관측](regression-baseline.md)을 기록했다. 시너지 시험 실패와 재시작 후 구독 잔존, 회차 불일치를 이관 전 문제로 구분했다. |
| 4. 시범 적용 · 검증 완료 | [라운드·창술사·배치 칸](pilot.md)을 이관했다. 기존 527건과 별도 전장 시험 3건의 결과·메시지가 유지됐고 신규 77건이 통과했다. 이관 방식을 다음 단계에도 적용한다. |
| 5. 공통 기반 · 검증 완료 | [전장 수명과 공통 코드](battle-lifetime.md)를 정리했다. 기존 편집 모드 604건의 결과를 유지했고 신규 16건과 동일한 특성 배정 조건의 전장 시험 3건이 통과했다. 재시작 후 남아 있던 시너지 구독을 제거했다. |
| 6. 기능별 이관 · 구현 완료 | 전장 기능, 캐릭터 자료, UI와 QA를 이관했다. [탐색기](architecture.md#연결된-파일을-찾는-법)와 [의존성 주입](architecture.md#전장에-기능을-연결하는-법)도 같은 기능 구조를 사용한다. |
| 7. [통합 검증](integration-results.md) | DI 이관본 `9e0cdfe`에서 플레이, 재시작, 씬 전환, 빌드와 성능을 확인했다. HUD에서 발견한 입력·배치 문제는 다음 단계에서 고친다. |
| 8. 2차 리팩토링과 최종 검토 | 조회·행동 계약을 분리하고 HUD 입력·정산 배치를 수정했다. 편집 모드 1,056건 통과, 기존 제외 5건, 영향받은 전장 시험 5건 통과, 어셈블리 참조 82건 통과. [결과와 제약](integration-results.md)을 함께 확인한다. |

## Phase 6 첫 이관

[라운드와 웨이브](../system/라운드와페이즈.md)부터 진행한다. 기존 `RoundIndex`를 화면과 마나 계산에서는 1부터 세는 회차로, `GetCurrentRoundDefinition`에서는 0부터 세는 배열 위치로 써서 첫 웨이브를 건너뛰었다.

1. 라운드 진행 상태가 현재 페이즈와 회차·시도를 소유한다. 기존 리스너는 전환 전후 값을 받아 화면과 연출만 갱신한다. 재도전은 같은 회차에서 시도만 바꾼다.
2. 화면과 수입에는 1부터 세는 회차를 전달한다. 전장 정의에서 웨이브를 선택하는 지점 한 곳에서만 배열 위치로 변환한다. 미리보기와 실제 생성이 같은 선택 결과를 읽는다.
3. 승패와 보상을 라운드에서 확정해 둔다. 화면은 다시 열릴 때 확정 결과를 조회한다. 자세한 전환 순서와 결정이 필요한 규칙은 [라운드와 효과 훅](round-and-effect-hooks.md)을 따른다.

개성 방어전의 정규 웨이브 5개를 모두 사용하고 5/5 승리 뒤 정산한다. 첫 전투는 2기에서 7기로 바뀌며 정비와 수입 기회도 한 번 늘어난다. Phase 5까지의 4/5 종료 기록은 비교용으로 보존한다. 원인이 분명한 오류는 이관 중 함께 고치고, 동시 승패 우선순위처럼 결과를 기획으로 정해야 하는 항목은 사용자와 결정한다.

### 개성 방어전에서 확인한 변화

| 관측 지점 | Phase 5 | Phase 6 |
|---|---|---|
| 정규 첫 웨이브 | 배열 위치 1의 2기 | 위치 0의 7기. 1성 5기와 2성 2기가 등장했다. |
| 첫 정비와 재도전 | 회차 1, 마나 1,000 | 회차와 마나는 유지했다. 패배 후 1회차 2번째 시도에 들어가고 이전 적 7기가 모두 사라졌다. |
| 정규 종료 | 4/5에서 승리 | 4회차 승리 후 12마나를 받아 965에서 977이 됐다. 5/5 승리 후에는 977을 유지했다. |
| 화면 복원 | 화면이 받은 임무 완수 알림에 의존 | HUD를 다시 켜도 클리어 5회가 표시되고 임무 완수와 승리 알림은 각각 한 번만 발생했다. |

첫 회차는 자연 전투에서 7기 모두 처치했다. 2~5회차는 전멸 알림을 주입했고 재도전 검증은 패배 알림을 주입했다. 실제 전장 설정은 엑스트라가 꺼져 있으며 기본 보상은 마나와 경험치가 모두 0이다. 엑스트라 승패와 0이 아닌 보상은 구성한 테스트 데이터로 확인한다.

### 라운드 이관 직후의 검증 결과

- 격리한 Unity 복사본에서 전장 4건이 모두 통과했다. 승리 후 HUD를 다시 열거나 HUD를 끈 상태로 승리해도 정산을 복원했다. 재시작 전후 구독 수 차이와 파괴된 구독 수는 0이었다.
- 편집 모드는 633건 중 602건 통과, 기존 시너지 실패 25건, 판정 불가 1건, 건너뜀 5건이다. Phase 5와 이름 및 인자가 같은 590건은 결과가 같았다. 기존 목록의 30건은 변경된 규칙에 따라 이름·인자·검증 대상이 달라졌거나 초기화 API와 함께 제거됐다. 새 목록에서만 발견된 43건은 모두 통과했다.
- 엑스트라와 0이 아닌 보상은 편집 모드에서 검증했다. 엑스트라 때 잔여 기회 표시와 HUD 재활성 시의 패배 화면은 별도 실행으로 확인하지 않았다. 실제 입력, 화면 렌더링과 플레이어 빌드는 통합 검증에 남겨 둔다. 기존 `SceneTransferStore` 중복 경고는 재현됐다.
- 로컬 실행 기록은 `tmp/phase3/results/`의 `editmode-20270102-002108.xml`, `battle-20270102-002438.xml`, `last-phase6compare.json`이다. 구현 커밋은 `cbb059d`와 `9f11707`이다.

### 캐릭터 자료 이관

커밋 `61e048c`에서 에셋 288개를 GUID와 함께 옮겼다. 소환수 32종과 소환술사 유닛 5종에서 중복된 심상 필드를 걷었다. 값이 있던 참조 32건을 제외한 YAML 참조는 이동 전후가 일치했다. 소환수의 소속은 소환술사별 8개 출전 구성을 기준으로 확인한다.

- 편집 모드 923건 중 897건 통과, 기존 상세 화면 실패 20건, 판정 불가 1건, 건너뜀 5건. 전투 13건과 경계 36건은 모두 통과했다.
- 애니메이션 도구의 입력과 출력 경로를 확인했다. 메뉴를 실행해 클립을 덮어쓰는 작업은 수행하지 않았다. 파랑 소환수 8종은 101번 애니메이터를 공유한다.
- 소환수 32종은 모두 Blue 능력치 표를 참조한다. 네 색상 표는 파일 내용이 같다. 다른 표와 시험용 전장 자료를 참조 여부만으로 게임에 연결하지 않는다.

### 배치·합성과 화면 이관

- 배치·합성은 전장 14건과 경계 62건을 통과했다. 드래그와 QA에서 상한 거절, 교환, 환원, 강화, 취소와 전투 중 거절을 비교했다.
- 화면 이관 후 편집 모드에서 기존의 상세 패널 실패 20건과 판정 불가 1건도 통과했다. 1,017건 중 통과 1,012건, 실패 0건, 기존 건너뜀 5건이다. 실제 UXML과 구성원 및 단계 노드를 기준으로 화면 시험을 갱신했다.
- 전장 15건이 통과했다. 격리된 640×480 화면에서 가상 마우스로 상세 패널을 조작하고, 열린 채로 전장을 재시작했다. 카메라를 전환하는 도중 재시작해도 카메라 트윈 경고가 없었다. 640×480에서 상세 카드가 일부 인디케이터를 덮었다. 정산·주요 버튼 검사와 별개로, 이 해상도의 카드 배치는 시각 확인이 필요하다.
- 로컬 복구 씬은 변경하지 않았다. 이관 전 `628f084`의 `ButtonHandler`는 로컬 `tmp/phase3/phase6-ui-archive`에도 보관했다. 당시 터미널 자료를 포함한 세 건이다. 이후 이관분은 [복구 자료 목록](integration-results.md#이전-씬-자료)에서 확인한다.

### 씬 진입과 재시작

- `b09c9f0`에서 공용 자료 이관과 [전장별 입력 및 복귀](../system/infra/씬수명과접근.md)를 분리했다. 씬에 지정된 편성과 전장 정의를 읽어 직접 실행과 재시작에 사용한다.
- 전장 시험 `battle-20270102-103004`는 17건 통과했다. 이후 리뷰 수정이 포함된 `editmode-20270102-103730`은 1,025건 통과, 기존 제외 5건이다. 두 실행의 소스가 달라 같은 버전의 통합 결과로 합산하지 않는다. 두 번째 전장 실행은 세션 전환 때 종료돼 결과가 없다.

### 전장 조립과 제작 도구

- `25004bd`에 전장·제작 도구·QA 어셈블리와 탐색기를 통합했다. 편집 모드에서 1,051건이 통과했고 5건은 기존 제외 대상이다.
- 후속 DI 개선에서 생성과 연결을 전투, 소환, 라운드로 분리했다. 각 화면은 필요한 계약을 선언한다. 편집 모드에서 실제 씬과 풀의 수신자, 기존 계약으로 새로운 화면을 연결하는 사례, 시너지 적용 후 합성 순서를 포함해 1,056건이 통과했다. 기존 5건은 제외했다.

## Phase 3 회귀 기준 기록

첫 교체 대상은 [정비 진입과 재도전 판정](assembly-boundaries.md#8-라운드-시범-이관)이다. [전장과 전환별 회귀 기준](regression-baseline.md)에 코드에서 예상한 값과 개명 후 빌드에서 관측한 결과를 구분해 기록한다.

| 구분 | 확보한 근거 | 추가 확인 |
|---|---|---|
| 컴파일 | 개명 후 Unity 복사본에서 프로젝트 코드 오류 0건, 경고 12건을 확인했다. | 어셈블리 이관 뒤 같은 조건에서 비교한다. |
| 테스트 | Unity 편집 모드 527건 중 496건 통과, 시너지 25건 실패, 5건 건너뜀, 1건 판정 보류. 개명 전 재구성본과 [기존 512건의 결과가 일치했다](regression-baseline.md#개명-전후-대조). | 이관 뒤 시험별 결과와 실패 사유를 대조한다. |
| 진행 규칙 | 당시 패배 한도와 라운드 전환 14건이 통과했다. 현재는 [진행 규칙](../../../Assets/Tests/Editor/Battle/Rounds/Domain/RoundProgressTests.cs)과 [세 번째 패배 시 종료](../../../Assets/Tests/Editor/Battle/Rounds/RoundCoordinatorTransitionTests.cs)를 검증한다. | 임시 전장에 결과 이벤트를 주입한 시험과 실제 전장 관측을 구분한다. |

| 시나리오 | 이관 전후 대조할 값 |
|---|---|
| 최초 정비와 일반 승리 | 배열 위치, 설정 회차, 화면 숫자, 미리보기, 스폰 구성, 마나 수입. Exit와 Enter 구독자가 각각 관측한 값을 구분한다. |
| 구매·배치·합성·환원 | 선택한 항목, 마나 전후 값, 칸 점유, 합성 생존자와 성급. 거절된 행동의 상태 변화 여부도 확인한다. |
| 정규 패배 1·2·3회 | 같은 회차 재진입 여부와 패배 횟수, 수입·스캔 횟수, 잠금 해제, 패배 통지와 정산 횟수 |
| 마지막 정규 승리 | 엑스트라 활성 여부별 임무 완수 통지, 확정 보상, 다음 페이즈 |
| 엑스트라 패배·퇴장과 재시작 | 정산 결과와 통지 횟수, 퇴장 버튼 상태, 재시작 후 이전 전투의 구독·예약 잔존 여부 |

회귀 기록은 기존 동작과 변경 영향을 구분하기 위한 자료다. [미결 플레이 규칙](round-and-effect-hooks.md#8-플레이-규칙-결정-항목)의 답을 기존 구현만으로 확정하지 않는다.

개성 방어전에서 첫 배열 항목을 건너뛰고 4/5에서 승리 정산으로 넘어갔다. [정규 승리와 정산](regression-baseline.md#정규-승리와-정산)에 실제 전투와 이벤트를 주입한 구간을 나눠 기록했다. 첫 회차와 정규 종료 기준을 바꾸는 결정은 시범 이관과 구분한다.

## 테스트와 완료 판정

전장 조립과 수명, 제작 도구·QA 어셈블리, 콘텐츠 탐색기와 DI 개선을 한 단위로 통합한다. 중간에는 컴파일과 변경 범위에 해당하는 규칙·참조 검사를 진행한다. 전체 플레이 경로는 리뷰를 반영한 최종 통합본에서 함께 검증한다. 실패하면 원인이 영향을 미치는 경로에 집중해 다시 확인한다.

테스트 코드의 전면 개편은 별도 작업으로 진행한다. 기능 이관 중에는 기존 검증을 재사용하고 바뀐 계약이나 동작에서 빠진 사례만 보강한다. 기존 실패는 이전 실행과 비교해 이번 변경으로 생긴 문제와 구분한다.

| 검증 대상 | 확인 방법과 통과 기준 |
|---|---|
| 규칙 | EditMode 테스트에서 비용 경계, 배치 상한, 연쇄 합성, 스탯 적용·해제, 재도전, 보상 중복 방지를 검사한다. 결과와 상태 변화를 함께 확인한다. |
| 이름과 데이터 | 변경 전후 스크립트 GUID, 직렬화된 값과 참조, UnityEvent 대상 메서드를 대조한다. 컴파일 후 씬·프리팹·ScriptableObject를 로드해 스크립트 누락이나 설정 손실이 없는지 확인한다. |
| 실제 조작 | 전장 진입 → 소환·스캔·배치·교환·합성·환원 → 전투 → 재도전 또는 승리 → 정산 → 재시작을 실제 입력 경로로 확인한다. 조작 결과와 화면 표시가 일치해야 한다. |
| 생명주기 | 정비·준비·전투 중 종료와 재진입을 시험한다. 구독·타이머·풀링 객체가 다음 판에 중복 반영되지 않아야 한다. |
| QA와 성능 | QA 명세와 구현의 일치 여부를 검사한다. 같은 전장·웨이브에서 프레임 시간과 메모리, 할당량을 이전 결과와 비교하고 차이를 설명한다. |
| 유지보수 | 이름 이관표의 옛 용어를 재검색하고 남은 사용처가 의도된 것인지 확인한다. 새 콘텐츠 추가 시 수정한 위치와 검증 절차가 개발 기준과 일치해야 한다. |

각 기능별로 기준 버전, 변경 범위, 실행한 시험, 결과, 미확인 항목을 남긴다. 기존 결함과 새 회귀를 구분한다. 정적 검색과 컴파일만으로 플레이 검증을 완료 처리하지 않는다. Unity 실행 검증은 사용자 화면과 입력을 건드리지 않는 격리 환경에서 진행한다.

## 작업 기록

- 조사 시점의 기존 변경에는 프로젝트 시간 설정, 작업 문서, 스크린샷과 복구 씬이 포함돼 있다. 이관 변경과 섞지 않는다.
- 최신 기획 근거는 인접 저장소의 `tactica-defense-resources/docs/기획서/07 게임 시스템 기획서.md`다. 기존 [기능 트리](../ur/game-system.md)의 `docs/planning` 링크는 현재 로컬 경로와 다르다.
- Opus 5.6 xhigh 독립 리뷰를 거쳐 사건 순서와 승패 확정, 정비와 선택 대기, 효과별 수명, 횟수 소모를 보완했다. [플레이 규칙 결정 항목](round-and-effect-hooks.md#8-플레이-규칙-결정-항목)은 코드 이관 전에 따로 확인한다.
- 폴더 구조를 아키텍처 문서에 통합했다. Opus 5.6 xhigh의 폴더 설계 리뷰 1회를 반영해 이관 중 연결 방식, 심상·전용 전술 지원 소유자, 정의와 동작의 식별 및 에디터 조회 경계를 명시했다. 미리보기 695건과 소환술사 4명의 심상 참조를 대조했다. 실제 이관과 Unity 탐색기 구현은 후속 단계다.
- 명명 규칙과 C# 작성 기준을 통합하고 편집기 제안을 추가했다. 기존 코드에도 금지 접미사 규칙을 적용해 타입 43개와 미리보기 화면 타입을 개명하고, 관련 테스트·씬·프리팹·QA·문서 참조를 갱신했다. 타입명 회귀 테스트를 추가했다. 기능별 책임 분리와 나머지 용어 이관은 후속 단계다.
- 기존 기본 어셈블리를 유지할 필요가 없다는 결정에 따라 [목표 참조 방향](assembly-boundaries.md#3-최종-참조-방향)을 확정했다. 시범 어셈블리 수 제한을 없앴다. Domain 자동 참조는 처음부터 끄고, 개별 콘텐츠 설정·구현을 공통 코드가 볼 수 없게 한다.

## 개명 결과와 후속 책임 분리

| 현재 구현 | 역할에 따른 이관 방향 |
|---|---|
| `RoundManager` | 페이즈·회차·시도는 `RoundProgress`, 진행 순서는 `RoundFlow`, Unity 시간과 리스너 연결은 `RoundCoordinator`가 맡는다. |
| `RoundCounterUiManager` | 회차 표시만 남긴 `RoundCounterView`로 옮긴다. |
| `MarketManager` | 소환 목록은 `SummonOffer`의 집합으로, 마나 상태는 `ManaBalance`로 분리하고 여러 기능에 걸친 요청은 `SummonTerminalFlow`가 조율한다. `SummonCoordinator`는 정비 입력을 연결한다. |
| `SummonTraitService.Distribute` | 소환수 종류별 특성 추첨은 `SummonTraitDraw.Draw`로 표현한다. |
| `SynergyIndicatorService.CalculateRatios` | 비율 계산은 `SynergyIndicatorRatioCalculator`, 표시는 `SynergyIndicatorView`가 맡는다. |
| `ActionStateTransitionService` | 행동 상태 전이를 판정하는 `ActionStateTransitionRule`로 표현한다. |
| `OnRoundLoseEventDto` | 소환술사 다운 사실이면 `SummonerDowned`, 승패가 확정된 뒤라면 `RoundLost`다. 발행 지점을 확인한다. |

### 변경한 타입 전체

기준 커밋의 이름은 과거 기록 검색용이다. 아래 표의 현재 타입은 1차 개명 시점의 이름이다. 역할 분리 후의 현재 위치는 [이관 상태표](migration-log.md#시스템별-이관-상태)에서 확인한다.

| 이전 타입 | 현재 타입 |
|---|---|
| BattlefieldData | BattlefieldAsset |
| RoundData | RoundDefinition |
| RewardData | RewardDefinition |
| FireArrowDefinitionData | FireArrowAsset |
| SkillDefinitionData | SkillAsset |
| StatusEffectDefinitionData | StatusEffectAsset |
| SummonerDefinitionData | SummonerAsset |
| SummonerLoadOutData | SummonerLoadoutAsset |
| SummonerUnitDefinitionData | SummonerUnitAsset |
| SynergyDefinitionData | SynergyAsset |
| RoleGroupDefinitionData | RoleGroupAsset |
| UnitDefinitionData | UnitAsset |
| UnitLoadOutData | UnitLoadoutAsset |
| UnitStatsByLevelData | UnitStatTableAsset |
| SceneData | BattleStart |
| SceneDataManager | BattleEntry · BattleExit |
| TimerManager | TimerScheduler |
| CameraControlManager | BattleCameraController |
| DefenderFusionManager | FusionFlow |
| LifeCrystalManager | LifeCrystalMarker |
| MarketManager | SummonCoordinator |
| RoundAggressorManager | WaveSpawner |
| RoundManager | RoundCoordinator |
| WaveManager | WaveMarker |
| AggressorSideSellManager | InvaderGrid |
| SummonTraitService, SummonTraitDistributor | SummonTraitDraw |
| SynergyManager | SynergyCoordinator |
| AlertManager | 호출이 없어 전장 조립 이관 중 제거 |
| SwitchViewManager | BattlePerspectiveView |
| MarketUiManager | SummonTerminalView |
| BattleLoseUiManager | BattleDefeatView |
| BattleSettlementData | BattleSettlementResult |
| BattleWinUiManager | BattleVictoryView |
| ClearAndExitUiManager | ClearAndExitView |
| RemainingAggressorCountUiManager | RemainingInvaderCountView |
| RoundCounterUiManager | RoundCounterView |
| RoundFailCountUiManager | RoundFailCountView |
| RoundUiManager | RoundPhaseView |
| SynergyIndicatorService | SynergyIndicatorRatioCalculator |
| ActionStateTransitionService | ActionStateTransitionRule |
| DefenderManager | SummonedUnitRoster |
| SummonerManager | SummonerRoster |
| UnitManager | UnitGeneratorBinding |
| RoundInfoViewer | NextWaveView |

### 사용처를 확인할 기존 타입

- `LifeCrystalManager`, `WaveManager`는 비어 있고 `UnitManager`는 생성기 필드만 보유한다. 세 타입 모두 기준 커밋의 조사 범위에서 직접 연결된 에셋을 찾지 못했다. 각각 `LifeCrystalMarker`, WaveMarker, UnitGeneratorBinding으로 개명했다. 기능 이관 시 남길지 결정한다. 소환술사 패배 이벤트와 과거 생명 크리스탈 이벤트는 각각 추적한다.
- `ShopUiEventHandler`는 이전 전장의 임시 구매 경로였다. 현재 구매는 `SummonOfferView`에서 `ISummonTerminal.TrySummon`으로 연결한다. 진영 전환은 `BattlePerspectiveView`와 `BattleCameraController`가 맡는다. 기존 `ButtonHandler`는 보관했다.
- `QaDispatch.cs`에는 명세·라우터·도구가 함께 있다. 독립적으로 변경되는 부분을 기준으로 파일 분리를 판단한다. 파일명과 같은 타입이 없다는 이유만으로 오류로 분류하지 않는다.
