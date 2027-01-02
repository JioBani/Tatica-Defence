# 전장 아키텍처 맵

이 문서는 현재 코드에서 변경할 곳을 찾는 목차다. [새 파일 배치 기준](refactoring/architecture.md#폴더-구조)과 [어셈블리 경계](refactoring/assembly-boundaries.md)는 별도 문서에서 관리한다. 아래 경로는 [Assets/Game/Battle](../../Assets/Game/Battle)을 기준으로 한다.

## 전장 흐름

| 시점 | 먼저 읽을 코드 | 이어지는 동작 |
|---|---|---|
| 진입 | [Bootstrap](../../Assets/Game/Battle/Bootstrap) | BattleBootstrap이 전장별 객체를 연결하고 UnitFlowFactory가 유닛의 상태와 행동 흐름을 만든다. BattleSkills와 BattleSynergies의 등록 목록으로 동작을 연결한다. |
| 정비 진입 | [Rounds](../../Assets/Game/Battle/Rounds)의 RoundProgress와 RoundFlow | 회차와 시도를 확정한 뒤 [정비와 재도전](system/라운드와페이즈.md)을 알린다. |
| 수입과 카드 | [Economy](../../Assets/Game/Battle/Economy)의 BattleEconomy와 [SummonTerminal](../../Assets/Game/Battle/SummonTerminal)의 SummonTerminalFlow | [마나, 추첨과 거래](system/소환터미널.md)를 확정하고 조회값을 갱신한다. |
| 소환 | [Units](../../Assets/Game/Battle/Units)의 UnitGenerator, SummonedUnitRoster | [새 생성 건](system/소환수.md)을 대기석에 넣는다. |
| 이동과 교환 | [Deployment](../../Assets/Game/Battle/Deployment)의 DeploymentBoard와 DeploymentFlow | [논리 칸](system/배치드롭존.md)의 점유를 확정한 뒤 유닛 위치를 표시한다. |
| 승급과 강화 | [Fusion](../../Assets/Game/Battle/Fusion)의 BasicFusionRule, EnhancementRule과 FusionFlow | [재료를 소비하고 생존자를 강화](system/합성.md)한 뒤 통지한다. |
| 시너지 적용 | [Synergies](../../Assets/Game/Battle/Synergies)의 SynergySession | [소속 종류 수, 적용 개체와 활성 단계](system/시너지.md)를 계산한다. 전투 도중 다운한 소환수도 그 전투의 구성에 남는다. |
| 미리보기와 전투 | [Waves](../../Assets/Game/Battle/Waves)의 WavePlanAssembler, NextWaveView와 WaveSpawner | [침략자](system/침략자.md)를 표시하고 전투에서 생성한다. |
| 판정과 종료 | [Rounds](../../Assets/Game/Battle/Rounds)의 RoundFlow와 [Settlement](../../Assets/Game/Battle/Settlement)의 승패 화면 | 임무 완수와 승패를 확정한다. 정산 창은 보관한 결과를 조회한다. |

## 유닛 한 기의 동작

[소환술사](system/소환술사.md), [소환수](system/소환수.md)와 [침략자](system/침략자.md)는 공통 유닛과 스폰 수명을 공유한다. 프리팹은 [Units/Infrastructure/Prefabs](../../Assets/Game/Battle/Units/Infrastructure/Prefabs), 화면용 체력 바와 애니메이션은 [Units/Presentation](../../Assets/Game/Battle/Units/Presentation)에 있다.

| 질문 | 책임과 구현 |
|---|---|
| 현재 어떤 행동을 하는가 | [UnitActionProgress](../../Assets/Game/Battle/Units/Domain/UnitActionProgress.cs)가 상태를 보유하고 UnitActionFlow가 [전이 순서](system/행동상태.md)를 정한다. |
| 능력치와 체력은 어디서 바뀌는가 | [유닛 규칙](../../Assets/Game/Battle/Units/Domain)의 UnitStats와 UnitStat, [행동 처리](../../Assets/Game/Battle/Units/Application)의 UnitStatSheet를 찾는다. [공통 유닛](system/유닛공통.md)에서 생성과 반환을 확인한다. |
| 누구를 공격하고 피해를 얼마나 주는가 | [Combat](../../Assets/Game/Battle/Combat)의 NearestTargetRule, DamageCalculator와 CombatResolver가 [대상](system/공격과타겟팅.md)과 [피해](system/데미지계산.md)를 결정한다. |
| 투사체가 늦게 도착하면 어떻게 되는가 | [발사와 적중](system/infra/투사체.md)에서 발사자·대상 생성 ID와 전투 시도를 확인한다. |
| 어떤 스킬과 효과가 실행되는가 | [스킬](system/스킬.md)은 Skills의 공통 시전 절차와 소유자별 실행으로 나눈다. [반응 대기열](system/infra/StatusEffect.md)은 Effects에서 관리한다. |
| 어떤 데이터와 그림을 쓰는가 | [공통 기반 맵](common-architecture-map.md)에서 공용 정의와 캐릭터별 자료를 찾는다. |

## 전장 사건과 화면

- `InvaderDefeated`는 한 기의 처치다. 아직 생성할 침략자가 없어야 `WaveCleared`로 전멸을 알린다. `SummonerDowned`는 해당 시도의 패배 입력이다.
- `MissionCompleted`는 마지막 정규 회차의 보상 확정이다. 엑스트라에 진입하면 최종 승패 통지와 시점이 다르다. 전장 종료는 `BattleWon` 또는 `BattleLost`로 전달한다.
- `SummonedUnitRosterChanged`, `SummonedUnitPlacementChanged`, `SummonedUnitFused`와 `SynergiesRecalculated`는 각각 명단, 배치, 합성과 시너지 갱신을 알린다.
- [전장 화면](system/전투UI.md)에서 카메라와 화면 종류별 경로를 확인한다. [공용 표시 대기열](../../Assets/Game/Battle/Hud/Presentation/Contracts/BattleUiQueue.cs)은 연출 순서와 취소를 관리한다.
