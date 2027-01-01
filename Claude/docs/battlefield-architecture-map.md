# 전장 아키텍처 맵

캐릭터별 자료는 [출전 구성의 참조 경로](refactoring/architecture.md#폴더-구조)를 따른다. 전장에서 사용할 웨이브는 [전장 에셋](../../Assets/Game/Content/Battlefields/Battlefield.asset)에서 확인한다.

[폴더 구조와 소유권](refactoring/architecture.md#폴더-구조) · [라운드와 훅](refactoring/round-and-effect-hooks.md) · [기존 파일 대조](refactoring/folder-preview.html)

현재 동작을 찾을 때 아래 클래스 목록을 사용한다. 새 파일을 배치할 때는 작업 대상이 공통 실행 규칙인지, 특정 캐릭터나 독립 콘텐츠인지 먼저 구분한다.

| 현재 출발점 | 이관할 책임 | 확인할 경계 |
|---|---|---|
| RoundCoordinator와 페이즈 | 회차·시도, 진행 순서, 시간, 표시 | [전장 시스템](refactoring/architecture.md#시스템을-수정할-때)에서 Rounds와 Waves를 분리 |
| SummonCoordinator와 드롭 처리 | 소환 목록, 마나, 칸 점유 | SummonTerminal이 요청하고 Economy와 Deployment가 각각 확정 |
| Summoner와 소환수 로드아웃 | 유닛 공통 상태, 각 캐릭터의 제작 자료와 전용 구현 | [소환술사 사례](refactoring/folder-layout.md#1-소환술사-한-명의-연결을-따라가기) |
| SkillFactory와 SynergyControllerFactory | 공통 처리, 실행 구현, 등록 | [의존 방향](refactoring/architecture.md#파일-배치와-코드-의존성)을 따라 조립 위치를 구분 |

**이관 전 클래스 목록** · 아래 경로와 타입은 현재 구현을 찾기 위한 기록이다. 새 코드의 배치와 등록 규칙은 위 아키텍처를 따른다.

## 1. 유닛

유닛 공통(소환수/침략자 모두 해당)의 능력치, 스탯, 데미지, 공격, 스킬, 행동 상태 관련 클래스.

### 1.1 유닛 기본

| 클래스 | 역할 | 경로 |
|--------|------|------|
| Unit | 모든 유닛의 기본 클래스. 스탯 시트, 상태머신, 체력바를 포함 | Unit/Scripts/Unit.cs |
| UnitGenerator | 씬에서 받은 풀로 유닛을 꺼내고 스킬 시전기에 팩토리·타이머 스케줄러를 전달한 뒤 `Unit.SetSpawn`을 호출한다. | [UnitGenerator.cs](../../Assets/Scenes/Battle/Feature/Unit/Unit/UnitGenerator.cs) |

### 1.2 스탯 시스템

| 클래스 | 역할 | 경로 |
|--------|------|------|
| UnitStatSheet | 유닛의 모든 스탯 시트. 성급/강화 변경 시 스탯 업데이트 | Assets/Game/Battle/Units/Application/UnitStatSheet.cs |
| UnitStat | 개별 능력치와 출처별 수정자 합산 | Assets/Game/Battle/Units/Domain/UnitStat.cs |
| StatModifier | 스탯 수정자 데이터 구조 (Flat/Percent 타입) | Assets/Game/Battle/Units/Domain/StatModifier.cs |

### 1.3 데미지 계산

| 클래스 | 역할 | 경로 |
|--------|------|------|
| DamageCalculator | 기획서 기반 데미지 공식 실행 | Assets/Game/Battle/Combat/Domain/DamageCalculator.cs |
| SkillCoefficient | 스킬 계수와 스탯으로부터 최종 계수값 계산 | Assets/Game/Content/Skills/SkillCoefficient.cs |

### 1.4 공격 시스템

[공격과 타겟팅](system/공격과타겟팅.md)에서 일반 공격과 불화살이 공유하는 발사·피해 경로를 확인한다. 발사 당시의 공격자가 유효할 때만 적중 훅을 전달한다.

| 클래스 | 역할 | 경로 |
|--------|------|------|
| Attacker | 대상 감지 및 공격 실행. DynamicRepeater로 공격 루프 관리. OnAttackHitEvent로 적중 이벤트 발행 | Assets/Game/Battle/Combat/Infrastructure/Attacker.cs |
| Victim | 피해를 받는 대상 컴포넌트. Hit 시 Attacker에 적중 알림 | Assets/Game/Battle/Combat/Infrastructure/Victim.cs |
| AttackStrike | 발사자 유무에 따라 피해 입력 선택과 적중 처리 | Assets/Game/Battle/Combat/Infrastructure/AttackStrike.cs |
| ProjectileFlight | 대상과 전투 시도, 도달과 만료 판정 | Assets/Game/Battle/Combat/Application/ProjectileFlight.cs |

### 1.6 스킬 시스템

| 클래스 | 역할 | 경로 |
|---|---|---|
| SkillCaster | 스폰별 스킬과 대기 시간 | Assets/Game/Battle/Skills/Infrastructure/SkillCaster.cs |
| SkillFactory | 구체 스킬 조립 | Assets/Game/Battle/Bootstrap/SkillFactory.cs |
| SkillCasting, ISkill | 시전과 발사 건별 적중·취소 | Assets/Game/Battle/Skills/Application/ |
| FireArrowSkill, FireArrowPresentation | 불화살 전용 동작과 연출 | Assets/Game/Skills/불화살/ |

### 1.7 행동 상태

| 클래스 | 역할 | 경로 |
|--------|------|------|
| UnitActionState | 유닛 행동 상태 enum (Idle/Move/Attack/Downed/Freeze/Waiting) | Assets/Game/Battle/Units/Domain/Contracts/UnitActionState.cs |
| ActionStateController | 유닛 행동과 Unity 리스너 연결 | Unit/ActionState/ActionStateController.cs |
| UnitActionProgress | 행동 상태 전환 판정 로직 (순수 C# 클래스) | Assets/Game/Battle/Units/Domain/UnitActionProgress.cs |

### 1.8 이동

| 클래스 | 역할 | 경로 |
|--------|------|------|
| Mover | 유닛의 이동 로직 및 Rigidbody2D 속도 제어 | Assets/Game/Battle/Units/Infrastructure/Mover.cs |

### 1.9 발사체

| 클래스 | 역할 | 경로 |
|--------|------|------|
| Projectile | 목표를 추적하며 충돌 판정 후 풀에 반환 | Assets/Game/Battle/Combat/Infrastructure/Projectile.cs |
| ProjectileGenerator | ObjectPooler를 통해 발사체 인스턴스를 생성하는 싱글톤 | Assets/Game/Battle/Combat/Infrastructure/ProjectileGenerator.cs |

### 1.10 체력바

| 클래스 | 역할 | 경로 |
|--------|------|------|
| HealthBar | HP 바 UI 렌더링. 성급에 따른 테두리 색 변경 | Unit/HealthBar/Scripts/HealthBar.cs |

### 1.11 유닛 데이터 (ScriptableObject)

| 클래스 | 역할 | 경로 |
|--------|------|------|
| UnitAsset | 유닛 식별 정보 (ID, 이름, 비용, 아이콘). 심상은 소환술사 정의에서 스폰 시 결정한다. | Common/Data/Units/UnitDefinitions/UnitAsset.cs |
| UnitStatTableAsset | 성급별 능력치 10종의 제작 원본 | Assets/Game/Content/Units/Infrastructure/UnitStatTableAsset.cs |
| UnitLoadoutAsset | 유닛 완전 설정 번들 (정의 + 스킬 + 스탯 + 성급별 비용) | Common/Data/Units/UnitLoadOuts/UnitLoadoutAsset.cs |
| SkillAsset | 스킬 정의 ScriptableObject | Assets/Game/Content/Skills/Infrastructure/SkillAsset.cs |
| SkillCoefficient | 스킬 계수 데이터 | Assets/Game/Content/Skills/SkillCoefficient.cs |
| StatScaling | 스탯 스케일링 정의 | Assets/Game/Content/Skills/StatScaling.cs |

---

## 2. 소환수

소환수(플레이어 유닛)의 라이프사이클, 합성(승급), 배치 관련 클래스.

### 2.1 소환수 관리

| 클래스 | 역할 | 경로 |
|--------|------|------|
| Defender | 소환수 개별 개체. 드래그 기능 및 배치 상태 관리 | Unit/Defender/Defender.cs |
| SummonedUnitRoster | 소환수 생성/제거/조회 및 배치 변경 감지. 싱글톤 | Unit/Defender/SummonedUnitRoster.cs |
| Placement | 소환수 배치 위치 enum (WaitingArea/BattleArea) | Unit/Defender/Placement.cs |

### 2.2 합성 (승급)

| 클래스 | 역할 | 경로 |
|--------|------|------|
| FusionCoordinator | 기본 합성(3개 승급) 자동 연쇄 및 강화 합성(드래그) 실행 관리. 싱글톤 | Fusion/Scripts/FusionCoordinator.cs |
| FusionGroupDetector | 동일 유닛 3개 이상의 기본 합성 그룹 탐지 (순수 로직) | Fusion/Scripts/FusionGroupDetector.cs |
| EnhancementFusionDetector | 3성+ 타겟과 동일 종류 2성/3성 재료 쌍의 강화 합성 탐지 (순수 로직) | Fusion/Scripts/EnhancementFusionDetector.cs |
| FusionCandidate | 합성 후보 데이터 (struct) | Fusion/Scripts/FusionCandidate.cs |
| EnhancementFusionResult | 강화 합성 결과 (struct) | Fusion/Scripts/EnhancementFusionResult.cs |

### 2.3 대기석 (배치 대기 영역)

| 클래스 | 역할 | 경로 |
|--------|------|------|
| WaitingAreaReferences | 대기석 슬롯 목록 관리. 싱글톤 | WaitingArea/Scripts/WaitingAreaReferences.cs |
| WaitingArea | 개별 대기석 슬롯. 드롭 규칙 (정비 페이즈만 이동 가능) | WaitingArea/Scripts/WaitingArea.cs |

---

## 3. 소환 터미널

소환(구매), 스캔(리롤), 잠금, 환원(판매), 배치상한 증가, 마나 충전 관련 클래스.

### 3.1 상점 로직

| 클래스 | 역할 | 경로 |
|--------|------|------|
| SummonCoordinator | 소환 터미널의 경제 로직 총괄 (마나, 스캔, 소환수 구매, 배치상한 증가, 판매) | Market/Scripts/SummonCoordinator.cs |
| MarketDefenderSlot | 상점 슬롯에 등장한 소환수 데이터 (유닛, 성급, 판매 여부) | Market/Scripts/MarketDefenderSlot.cs |
| MarketUnitRoller | 리롤 시 소환수 성급과 코스트를 확률에 따라 결정 | Market/Scripts/MarketUnitRoller.cs |

### 3.2 판매

| 클래스 | 역할 | 경로 |
|--------|------|------|
| DefenderSellZone | 드래그 끝 지점이 판매 영역인지 판정하고 판매 처리 | Market/Scripts/DefenderSellZone.cs |
| DeploymentCell | 아군 배치 영역에서 배치 룰 검사 및 강화 합성 처리 | Assets/Game/Battle/Deployment/Presentation/DeploymentCell.cs |
| AggressorSideSell | 적군 판매 슬롯에 점유하는 유닛 관리 | Sell/Scripts/AggressorSideSell.cs |
| InvaderGrid | 적군 판매 슬롯 목록 관리 및 빈 슬롯 조회 | Sell/Scripts/InvaderGrid.cs |

### 3.3 설정 데이터 (ScriptableObject)

| 클래스 | 역할 | 경로 |
|--------|------|------|
| ManaIncomeConfig | 라운드별 기본 마나, 이자, 연승/연패 보너스 설정 | Common/Data/Configs/ManaIncomeConfig.cs |
| PlacementConfig | 초기 배치상한 및 레벨업 테이블 (배치상한과 비용 정의) | Common/Data/Configs/PlacementConfig.cs |
| StarProbabilityConfig | 배치상한 레벨별 소환수 성급(1/2/3성) 등장 확률 설정 | Common/Data/Configs/StarProbabilityConfig.cs |

### 3.4 상점 UI

| 클래스 | 역할 | 경로 |
|--------|------|------|
| SummonTerminalView | 마나 표시, 배치 증가/재스캔/스캔 잠금 버튼, 터미널 열기/닫기 관리 | Ui/Scripts/SummonTerminalView.cs |
| DefenderSlot | 상점 슬롯의 소환수 이미지, 성급, 마나 표시 및 구매 처리 | Ui/Scripts/DefenderSlot.cs |
| ShopUiEventHandler | 상점의 소환수 구매 버튼 클릭 처리 및 배치 제약 검증 | Ui/Scripts/ShopUiEventHandler.cs |
| StarRatesPanel | 마켓 레벨에 따른 성급별 등장 확률 표시 UI | Ui/Scripts/StarRatesPanel.cs |
| DefenderPlacementLimitText | "현재 배치/최대 배치" 표시 텍스트 갱신 | Ui/Scripts/DefenderPlacementLimitText.cs |

---

## 4. 라운드

라운드 진행, 페이즈(정비/전투), 승패 조건 관련 클래스.

### 4.1 라운드 관리

| 클래스 | 역할 | 경로 |
|--------|------|------|
| RoundCoordinator | 라운드 진행 계약과 Unity 시간·에셋·리스너 연결 | Round/RoundCoordinator.cs |
| RoundProgress | 회차, 누적 패배, 재도전, 종료와 엑스트라 판정 | Assets/Game/Battle/Rounds/Domain/RoundProgress.cs |
| RoundFlow | 행동 요청과 시스템 입력 처리, 정비 진입과 통지 순서 | Assets/Game/Battle/Rounds/Application/RoundFlow.cs |
| RoundPhase | 라운드 페이즈 enum (Maintenance/Ready/Combat/End/RoundLose/BattleWin/BattleLose) | Assets/Game/Battle/Rounds/Domain/Contracts/RoundPhase.cs |
| WaveMarker | 웨이브 관리 (현재 미구현) | Round/Wave/WaveMarker.cs |

### 4.2 라운드 UI

| 클래스 | 역할 | 경로 |
|--------|------|------|
| RoundPhaseView | 라운드/페이즈 전환 시 패널 애니메이션 표시 | Ui/Scripts/RoundPhaseView.cs |
| NextWaveView | 정비 페이즈에서 다음 라운드 침략자 프리뷰 표시 | Round/NextWaveView.cs |
| BattlePerspectiveView | 아군/적군 진영 전환 버튼과 라운드 정보 표시 관리 | Ui/Scripts/BattlePerspectiveView.cs |
| RoundFailCountView | 남은 라운드 실패 횟수 표시 | Ui/Scripts/RoundFailCountView.cs |
| BattleVictoryView | 전투 승리 패널 표시 및 씬 전환 | Ui/Scripts/BattleVictoryView.cs |
| BattleDefeatView | 전투 패배 패널 표시 및 씬 전환 | Ui/Scripts/BattleDefeatView.cs |

---

## 5. 침략자

침략자(적 유닛) 스폰, 웨이브, 전장 데이터 관련 클래스.

### 5.1 침략자 유닛

| 클래스 | 역할 | 경로 |
|--------|------|------|
| Aggressor | 침략자 유닛. 다운 시 오브젝트 풀 반납, 방어선 진입 시 즉시 제거 | Unit/Aggressor/Scripts/Aggressor.cs |
| AggressorPreview | 프리뷰 모드에서 침략자를 Freeze 상태로 고정하고 등장 숫자 표시 | Unit/Aggressor/Scripts/AggressorPreview.cs |
| AggressorSample | 침략자 그룹의 등장 숫자를 텍스트로 표시하는 UI 컴포넌트 | Unit/Aggressor/Scripts/AggressorSample.cs |

### 5.2 스폰 관리

| 클래스 | 역할 | 경로 |
|--------|------|------|
| WaveSpawner | Combat 진입 시 SpawnEntry를 순회하며 침략자를 시간차 비동기 스폰 | Round/WaveSpawner.cs |

### 5.3 전장 데이터 (ScriptableObject)

| 클래스 | 역할 | 경로 |
|--------|------|------|
| BattlefieldAsset | 전장 메타데이터 (이름, 타입, 라운드 목록) | Common/Data/Battlefields/BattlefieldAsset.cs |
| BattlefieldAsset.RoundDefinition | 라운드의 모든 침략자 스폰 정보 (내부 클래스) | (위와 동일) |
| BattlefieldAsset.SpawnEntry | 침략자 유닛, 수량, 스폰 시간, 성급 정의 (내부 클래스) | (위와 동일) |
| BattlefieldAsset.BattlefieldType | 전장 타입 enum (일반/정예/보스) | (위와 동일) |
| BattlefieldAsset.RewardDefinition | 전장 클리어 시 보상 정의 (내부 클래스) | (위와 동일) |

### 5.4 방어선 (라운드 실패 판정)

| 클래스 | 역할 | 경로 |
|--------|------|------|
| LifeCrystalAttacker | 침략자 방어선 통과 시 라운드 실패 이벤트 발행 | LifeCrystal/Scripts/LifeCrystalAttacker.cs |
| LifeCrystalMarker | 생명력 크리스탈 관리 (현재 미구현) | LifeCrystal/Scripts/LifeCrystalMarker.cs |

---

## 6. 시너지

시너지 데이터 정의 및 런타임 효과 적용 시스템.

### 6.1 시너지 데이터

| 클래스 | 역할 | 경로 |
|--------|------|------|
| SynergyAsset | 시너지 정의 ScriptableObject (id, displayName, icon, synergyType, tiers) | Common/Data/Synergies/SynergyAsset.cs |
| SynergyTier | 시너지 단계별 정의 struct (requiredCount, constants) | Common/Data/Synergies/SynergyTier.cs |
| SynergyType | 시너지 종류 enum (SummonerEffect / SummonTrait) | Common/Data/Synergies/SynergyType.cs |
| SynergyId | 시너지 고유 식별자 enum | Common/Data/Synergies/SynergyId.cs |

### 6.2 시너지 프레임워크

| 클래스 | 역할 | 경로 |
|--------|------|------|
| SynergyCoordinator | 소환술사와 특성 구성, 전장별 시너지 연결 | Synergy/Scripts/SynergyCoordinator.cs |
| SynergySession | 배치에 따른 단계와 효과 차이 계산 | Assets/Game/Battle/Synergies/Application/SynergySession.cs |
| SynergyActivation | 시너지 구성 수와 활성 단계의 읽기 전용 조회 | Synergy/Scripts/SynergyActivation.cs |
| SynergyController | 소속과 활성 단계에 따라 개체별 효과 적용·회수 | Synergy/Scripts/SynergyController.cs |
| SynergyControllerFactory | 씬에서 Bootstrap 등록 목록과 전장 객체를 연결 | Synergy/Scripts/SynergyControllerFactory.cs |
| SynergyStatusEffect | 현재 단계로 효과를 활성화·갱신하고 해제 시 구독 정리 | Synergy/Scripts/SynergyStatusEffect.cs |
| BattleSynergies | 시너지별 구현과 동작 키 등록 | Assets/Game/Battle/Bootstrap/BattleSynergies.cs |
| EffectReactionQueue | 사건별 우선순위와 후속 행동 관리 | Assets/Game/Battle/Effects/Application/EffectReactionQueue.cs |

### 6.3 SE HookProvider (공격 적중 훅)

| 클래스 | 역할 | 경로 |
|--------|------|------|
| IEffectReaction | 전용 효과의 사건 판정과 후속 행동 요청 | Assets/Game/Battle/Effects/Application/Contracts/IEffectReaction.cs |
| OnAttackHitHookProvider | Attacker의 적중 사건에서 AttackHit을 꺼내 반응 대기열에 전달 | Assets/Game/Battle/Effects/Infrastructure/OnAttackHitHookProvider.cs |

---

## 보조: 이벤트 (GlobalEventBus DTO)

피처 간 통신에 사용되는 이벤트 DTO 목록.

| 클래스 | 발행 시점 | 경로 |
|--------|----------|------|
| OnDefenderDragEventDto | 소환수 드래그 시작/종료 | Events/OnDefenderDragEventDto.cs |
| OnDefenderPlacementChangedEventDto | 소환수 배치 위치 변경 (대기석/전장) | Events/OnDefenderPlacementChangedEventDto.cs |
| OnDefenderFusedEventDto | 소환수 합성 완료 시 | Events/OnDefenderFusedEventDto.cs |
| OnManaNotEnoughDto | 마나 부족 시 | Market/Scripts/OnManaNotEnoughDto.cs |
| RoundAggressorCompletedEventDto | 라운드의 모든 침략자 처치 시 | Events/RoundAggressorCompletedEventDto.cs |
| OnRoundLoseEventDto | 침략자 방어선 통과 (라운드 실패) | Events/OnRoundLoseEventDto.cs |
| OnBattleWinEventDto | 전투 승리 (모든 라운드 클리어) | Events/OnBattleWinEventDto.cs |
| OnBattleLoseEventDto | 전투 패배 (크리스탈 파괴) | Events/OnBattleLoseEventDto.cs |
| OnLifeCrystalPointChangedEventDto | 생명력 크리스탈 HP 변화 | Events/OnLifeCrystalPointChangedEventDto.cs |

---

## 보조: 기타

| 클래스 | 역할 | 경로 |
|--------|------|------|
| BattleCameraController | 페이즈/뷰 전환 시 카메라 위치/줌 애니메이션 | CameraControl/Scripts/BattleCameraController.cs |
| ObjectPoolingReferences | 풀링할 유닛 프리팹 참조. 싱글톤 | ObjectPool/Scripts/ObjectPoolingReferences.cs |
| AlertLogger | 디버그 알림 메시지 출력. 싱글톤 | Ui/Scripts/AlertLogger.cs |
| StatInfoPanel | 클릭된 유닛의 상세 스탯 패널 표시 | Ui/Scripts/StatInfoPanel.cs |
| StatCell | 유닛 스탯 하나를 표시하는 그리드 셀 | Ui/Scripts/StatCell.cs |
| UnitStatKindExtensions | 스탯 종류별 표시명과 포맷 규칙 확장 메서드 | Ui/Scripts/UnitStatKindExtensions.cs |
| ButtonHandler | 적군 진영 표시 버튼의 카메라 애니메이션 처리 | Ui/Scripts/ButtonHandler.cs |
