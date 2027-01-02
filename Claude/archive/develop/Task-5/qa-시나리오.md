# QA 시나리오 — Task-5 최근접 타겟 우선순위

> 재실행 가능한 자동 검증 시나리오. QA 엔드포인트(`qa_index`/`qa_call`/`qa_await`, 게이트웨이) 또는 `QaApi.*` 직접 호출로 구동한다.
> 검증 대상 완료 정의:
> - **DoD-S1**: 공격 주체가 사거리 안 적 후보 중 **최근접** 대상을 타겟(진입 순서 아님).
> - **DoD-S2**: 현재 타겟이 **다운**되면 남은 후보 중 **다음으로 가장 가까운** 대상으로 재타겟.
> - 체크리스트: (3) 사거리 이탈 후 재선정도 최근접 / (4) 타겟 정상 보유 중엔 더 가까운 적 진입해도 비교체.

## 전제 (수동 경계)

1. Unity 에디터 **Play 모드 진입 + 전장(Battle) 진입**(SceneData 셋업)이 되어 있어야 한다. 관측 커맨드는 런타임 상태(RoundManager 등)를 읽으므로 Edit 모드에선 성립하지 않는다.
2. QA 게이트웨이 도구(`qa_index`/`qa_call`/`qa_await`)가 MCP 세션에 노출되어 있어야 한다.

## 관측면 한계 (설계상 주의)

`GetCombatState` 스키마는 defenders/aggressors 각각의 위치·체력·actionState 는 주지만 **"어느 디펜더가 어느 어그레서를 타겟 중인지"의 링크 필드가 없다.** 따라서 타겟 선정 결과는 **간접 관측**한다:
- 타겟은 "체력이 깎이는(=공격받는) 어그레서" 로 추론한다. `SetTimeScale`/`Step` 으로 전투를 프레임 단위 전진시키며 프레임 간 health 델타가 발생한 어그레서를 현재 타겟으로 본다.
- 또한 `ForceSpawnAggressor`(적 강제 스폰)·`SetStat` 등 셋업 치트는 **미구현(DEFER)** 이라, "먼 적이 먼저 진입" 같은 결정적 구도를 강제로 만들 수 없다 → 조직적(organic) 스폰을 관측해 최근접성만 판정한다.

---

## 스텝 시퀀스 (행동 → 관측 → 판정)

### S0. 사전 상태 확인
- **행동**: `qa_call GetBattleState`
- **관측**: phase/round/mana 스냅샷 통째 로그.
- **판정**: phase 가 관측 가능한 상태(Maintenance/Ready/Combat)인지. 아니면 중단 + 보고.

### S1. 디펜더 1기 배치 (DoD-S1/S2 공용 무대)
- **행동**: `OpenTerminal` → `SummonUnit{slotIndex:0}` → `GetBenchState` 로 대기석 유닛 instanceId 확보 → `PlaceUnit{unitInstanceId, position:{lane:1,column:2}}` (레인 중앙, 사거리 안에 어그레서가 지나가도록).
- **관측**: `GetGridState` 로 배치 확인(placedCount, position). `GetBenchState`.
- **판정**: placed=true, 해당 유닛이 BattleArea(lane1,col2)에 존재.

### S2. 전투 시작 + 최초 타겟 획득 시점 포착 (DoD-S1)
- **행동**: `StartCombat` → `qa_await RunUntil{condition:{type:"aggressorDied"}, timeoutMs:28000, freezeOnTrigger:true}` **대신**, 최초 획득 순간을 잡기 위해 다음을 쓴다:
  - `SetTimeScale{scale:0.1}` 로 감속 → 짧은 간격으로 `GetCombatState` 를 반복 폴링하여 **디펜더 사거리 안에 어그레서가 2기 이상 동시에 존재하는 첫 프레임**을 찾는다.
  - 그 프레임에서 `Pause` 로 고정.
- **관측(풍부히)**: 고정 프레임의 `GetCombatState` **원문 통째** 로그. 디펜더 worldPosition, 각 어그레서 worldPosition·health·actionState 전부.
- **판정 (DoD-S1)**:
  1. 디펜더 사거리(AttackRange) 안에 든 어그레서 후보 집합을 worldPosition 거리로 계산.
  2. 이후 몇 프레임 `Step{frames:N}` 전진시키며 health 델타가 최초로 생긴 어그레서 = 실제 타겟.
  3. **기대**: 실제 타겟 == 후보 중 디펜더에서 최근접. **불일치면 DoD-S1 실패** (진입 순서로 골랐을 가능성).

### S3. 타겟 다운 후 재타겟 (DoD-S2)
- **행동**: S2 의 타겟이 죽을 때까지 `Resume`→`SetTimeScale{scale:1}` 진행, `qa_await RunUntil{condition:{type:"aggressorDied"}, freezeOnTrigger:true}` 로 **한 마리 죽는 순간** 고정.
- **관측(풍부히)**: 죽는 순간 `GetCombatState` 원문. 남은 어그레서들의 worldPosition·health·actionState(Downed 포함).
- **판정 (DoD-S2)**:
  1. 방금 다운된(또는 소멸) 타겟을 제외한, 사거리 안 남은 어그레서 후보를 거리 계산.
  2. `Resume` 후 몇 프레임 전진하며 다음으로 health 델타가 생긴 어그레서 = 새 타겟.
  3. **기대**: 새 타겟 == 남은 후보 중 **최근접**. **불일치면 DoD-S2 실패.**
- **재개 책임**: RunUntil freeze 이후 반드시 `Resume` 로 재개.

### S4. 타겟 유지 중 비교체 (체크리스트 4)
- **행동**: 타겟을 정상 보유(Attack 중)한 디펜더 관측 중, 더 가까운 어그레서가 새로 사거리에 진입하는 구간을 `SetTimeScale{scale:0.25}` 로 관측.
- **관측**: 진입 전/후 `GetCombatState` 원문 2 스냅샷. 새 진입 어그레서가 기존 타겟보다 가까운지 거리 계산.
- **판정**: 더 가까운 적이 진입해도 health 델타 대상(=타겟)이 **바뀌지 않아야** 한다. 바뀌면 체크리스트 4 위반.

---

## 판정 요약 매핑

| 스텝 | 완료 정의 | 판정 방법 |
|------|-----------|-----------|
| S2 | DoD-S1 | 사거리 내 최근접 == 실제 피격 어그레서 |
| S3 | DoD-S2 | 타겟 다운 후 남은 최근접 == 새 피격 어그레서 |
| S4 | 체크리스트4 | 더 가까운 진입에도 타겟 불변 |

## 운영 제약 (준수)
- 단일 호출 `timeoutMs ≤ 28000`. 더 긴 대기는 timeout 받고 재무장.
- `RunUntil`/`Step`(blocking:true)는 `qa_await` 로. 그 외 동기 `qa_call`.
- `RunUntil` 은 호출 시점 이후 새 엣지만 반응. freeze 후 `Resume` 재개 책임.

## 보조 검증 (Edit 모드 · Play 불필요)
- `run_tests EditMode Tests.Editor.NearestTargetSelectorTests` — 순수 선정 서비스(NearestTargetSelector) 단위 검증. DoD-S1(최근접 선정)·DoD-S2(다운 제거 후 다음 최근접)·tie-break·널 계약을 서비스 레벨에서 확인. **단, Attacker 통합(3 재타겟 계기 배선, 비교체 가드)은 이 테스트 범위 밖 — 위 S2~S4 라이브 시나리오로만 확인 가능.**
