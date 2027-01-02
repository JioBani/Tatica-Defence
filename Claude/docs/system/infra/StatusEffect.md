# 상태효과와 전투 반응

[설계 원칙](../../refactoring/round-and-effect-hooks.md)에서 계산 개입·사건 반응·지속 조건을 구분한다. 여기서는 현재 구현된 적중과 행동 전환의 반응 경로를 다룬다.

## 효과를 만들거나 해제할 때

- [StatusEffectController](../../../../Assets/Game/Battle/Effects/Infrastructure/Contracts/StatusEffectController.cs)가 부착·갱신·만료와 제거를 관리한다. [공통 공급자](../../../../Assets/Game/Battle/Effects/Infrastructure/Contracts/StatusEffectHookProvider.cs)는 효과의 등록과 해제를 관리한다. [전장 반응 공급자](../../../../Assets/Game/Battle/Effects/Infrastructure/EffectReactionProvider.cs)는 효과에 직접 구현된 반응과 [IEffectReactionSource](../../../../Assets/Game/Battle/Effects/Infrastructure/Contracts/IEffectReactionSource.cs)가 제공한 반응을 처리한다.
- 전장에 속한 [연결부](../../../../Assets/Game/Battle/Effects/Infrastructure/)가 실제 이벤트를 구독한다. 입력값은 [적중](../../../../Assets/Game/Battle/Combat/Domain/Contracts/AttackHit.cs)과 [행동 전환](../../../../Assets/Game/Battle/Units/Domain/Contracts/UnitStateChange.cs)으로 분리한다.
- 효과를 제거할 때는 그 효과가 만든 수정자와 구독을 해제한다. 반환 뒤 같은 객체를 다시 꺼내도 이전 스폰의 상태를 적용하지 않는다. [전투와 풀 수명](../../refactoring/units-and-combat.md#풀과-투사체)을 참고한다.

## 반응을 추가할 때

1. [IEffectReaction](../../../../Assets/Game/Battle/Effects/Application/Contracts/IEffectReaction.cs)에 대상 사건과 우선순위를 명시한다. 현재 전장에서는 [EffectKey](../../../../Assets/Game/Battle/Effects/Domain/Contracts/EffectKey.cs)로 효과 종류와 소유 유닛의 생성 건을 구분한다.
2. 사건을 관찰할 때 판정에 필요한 값을 읽고, 변경할 행동을 [IEffectRequests](../../../../Assets/Game/Battle/Effects/Application/Contracts/IEffectRequests.cs)에 넣는다. 이 시점에 추가 피해를 직접 적용하면 다른 반응이 같은 타격을 다른 조건으로 관찰한다.
3. [EffectReactionQueue](../../../../Assets/Game/Battle/Effects/Application/EffectReactionQueue.cs)는 우선순위와 효과 키로 순서를 정한다. 같은 사건의 반응을 판정한 뒤 요청 순서대로 실행한다. 파생 사건의 요청은 이미 대기 중인 행동 뒤에 들어간다.
4. 실행 직전에 전투 시도, 대상의 생성 건과 출처 수명을 확인한다. 독립 수명인 행동만 출처가 사라진 뒤에도 실행할 수 있다. 원인 경로에 이미 참여한 효과가 자기 결과를 반복해서 발동시키지 않도록 한다.

[시너지](../시너지.md) · [공격과 타겟팅](../공격과타겟팅.md) · [능력치](../유닛공통.md)

## 개별 효과와 전장 연결

[ISynergyEffectHost](../../../../Assets/Game/Battle/Synergies/Application/Contracts/ISynergyEffectHost.cs)가 능력치, 같은 시너지 소유자, 행동 생성을 제공한다. [시너지별 구현](../시너지.md#항목별-구현)은 생성 ID와 사건 값을 받는다. 공통 반응 처리와 단계별 능력치 변경은 [공용 부품](../../../../Assets/Game/Battle/Effects/Components)에 둔다.

예를 들어 [총잡이](../../../../Assets/Game/Summoners/빌지워터/Synergy/Application/GunslingerEffect.cs)는 적중 횟수를 세고 추가 피해를 요청한다. [전장 연결부](../../../../Assets/Game/Battle/Effects/Infrastructure/UnitEffectTarget.cs)가 실제 타격을 처리한다. [표시 구현](../../../../Assets/Game/Summoners/빌지워터/Synergy/Presentation/GunslingerPresentation.cs)은 결과를 보여 준다.

## 적용 중인 수명 규칙

전장 하나에서 한 대기열을 공유한다. [SpawnedUnits](../../../../Assets/Game/Battle/Units/Infrastructure/Contracts/SpawnedUnits.cs)로 생성 ID에 대응하는 유닛을 조회한다. `UnitGenerator`가 생성한 유닛의 훅 연결부에 이를 전달한다. 우선순위가 같은 반응은 키 순서로 실행하며 현재 구현한 효과의 우선순위는 모두 0이다.

시너지 효과는 소속 유닛과 비소속 유닛 모두 `SynergyStatusEffect`를 쓴다. 단계가 내려가면 시너지 적용을 관리하는 쪽에서 제거한다. 효과가 스스로 만료를 요청해 중복으로 정리하지 않는다. 전쟁기계의 다운 시 회복은 출처가 사라진 뒤에도 적용할 수 있지만 대상의 생성 건과 전투는 유효해야 한다.

2027-01-02 편집 모드 817건 중 791건이 통과했다. 기존 상세 화면의 실패 20건, 보류 1건과 건너뜀 5건이 남았다. 전장 시험 13건과 어셈블리 참조 검사 36건이 통과했다.
