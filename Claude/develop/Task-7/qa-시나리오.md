# QA 시나리오 — Task-7 정규·엑스트라 라운드 구성 및 자동 연장

> 재실행 가능한 라이브 검증 절차. Battle 씬 Play 진입 상태 전제.
> DoD: ①정규 마지막 클리어 후 엑스트라 활성이면 무입력 자동 연장(끝없이) / ②엑스트라 비활성이면 정규 클리어 즉시 종료 / ③엑스트라 회차 상승 시 난이도 복리 상승·스탯 배수 적용.

## 환경 / 제약

- 현재 배치 전장 '개성 방어전'(Normal, 정규 5라운드)은 **엑스트라 비활성**(`ExtraRounds.enabled=false`, `baseRound.spawnEntries` 비어있음).
  → 비활성 종료(DoD②)는 현행 전장으로 직접 검증 가능.
- QA 명세(qa-spec.json)에 **엑스트라 활성 구성 주입·라운드 진행 강제 커맨드가 없음**(GetBattleState 등 관측만). authored 엑스트라 활성 전장 에셋도 없음.
  → 지시서 §주의(엔드포인트 부족 시 다른 MCP 도구로 보완)대로 `execute_code` 로 런타임 config 주입 + 실제 코드 경로 구동으로 보완.
- **ExtraRounds 는 ScriptableObject 필드**라 Play 종료 후에도 변경이 잔존 → 모든 조작을 `try/finally` 로 **알려진 원본 상수**(enabled=false, base=0, growth=1.5, baseRound 비움)로 원복. 런타임 상태(RoundIndex·endPhaseDuration·phase)는 Play 종료로 리셋되나 명시 복구도 수행.
- `manage_editor{action:play}` 진입 → 검증 → `manage_editor{action:stop}` 종료.

## 검증 대상 코드 (실제 shipped 코드를 직접 호출)

- `ExtraRoundDifficultyScaler.GetDifficultyPercent(config, ordinal)` — 순수 산식.
- `RoundManager.GetCurrentRoundData()` / `RoundManager.CurrentExtraOrdinal` — 라운드 라우팅.
- `RoundAggressorManager.ApplyExtraRoundDifficulty(unit)` (private, 반사 호출) + `UnitGenerator.GenerateAggressor` — 스폰 침략자 배수 적용.
- `RoundManager.WaitAndTransitionToMaintenance` 의 종료↔연장 분기 — `RequestStateChange(End)`(public) 로 실제 상태머신 구동 후 결과 phase 판독.

## 스텝

### S-A. DoD③ 산식 (execute_code, 순수)
`new ExtraRoundDifficultyScaler()` 로 두 config(base0/growth1.5, base0.3/growth2)에 대해 서수 0~4 의 배수를 실제 호출.
판정: `(1+base)·growth^n − 1` 정확, 단조 증가, 회차 증분 가속(가파른 상승), 음수 서수·growth≤1·null 계약 위반 예외.

### S-B. DoD① 라운드 라우팅 (execute_code, SO 주입 + 반사, try/finally)
엑스트라 활성 주입 + baseRound 를 rounds[0] 엔트리로 채움. `RoundIndex` 백킹필드를 반사로 세팅해:
- `normalCount-1`(정규 마지막): `CurrentExtraOrdinal==-1`, `GetCurrentRoundData()==rounds[last]`.
- `normalCount`(엑스트라0): `==0`, `==extra.baseRound`.
- `normalCount+2`(엑스트라2): `==2`, `==extra.baseRound` (끝없이 이어짐).
- 엑스트라 활성 + baseRound 빈 경우: `GetCurrentRoundData()` 가 `InvalidOperationException`(조용한 빈라운드 진행 금지).

### S-C. DoD③ 난이도 적용 (execute_code, 실제 스폰 + 반사, try/finally + despawn)
base0.3/growth2 주입. `UnitGenerator.GenerateAggressor(공뇽,1)` 로 실제 침략자 스폰 → `RoundIndex` 로 서수 0·2 세팅 → private `ApplyExtraRoundDifficulty` 호출:
- 서수0(pct0.3): MaxHealth ×1.3, Attack ×1.3, Health==MaxHealth(RecoverFullHealth).
- 서수2(pct4.2): MaxHealth ×5.2, Attack ×5.2.
- 서수2 > 서수0 (회차 상승 ramp). 정규(-1)면 미적용(불변).
스폰 유닛 despawn 후 원복.

### S-D. DoD② 즉시종료 (라이브 상태머신, 비활성 현행 전장)
`endPhaseDuration=0.05` 반사 세팅, `RoundIndex=normalCount-1`, `RequestStateChange(End)` → async 전이 후 `CurrentState==BattleWin`.

### S-E. DoD① 자동연장 (라이브 상태머신, 활성 주입) + 원복
엑스트라 활성 주입, `RoundIndex=normalCount-1`, `RequestStateChange(End)` → async 전이 후:
`CurrentState==Maintenance`(BattleWin 아님), `RoundIndex==normalCount`(엑스트라 진입), `CurrentExtraOrdinal==0`, `GetCurrentRoundData()==extra.baseRound`.
이후 SO/런타임 전체 원복.

## 판정 매핑

| DoD | 방법 | 결과(2026-07-12) |
|-----|------|------|
| ① 정규+엑스트라 구성·자동 연장 | S-B 라우팅 + S-E 라이브 연장 | PASS |
| ② 비활성 즉시 종료 | S-D 라이브 BattleWin | PASS |
| ③ 회차별 난이도 복리 상승·배수 적용 | S-A 산식 + S-C 실제 스폰 적용 | PASS |

## 관측면 한계 / 보완

- 엑스트라 활성 authored 전장·주입 QA 커맨드 부재 → 런타임 config 주입으로 보완(실제 RoundManager/Scaler/AggressorManager 코드 경로를 그대로 구동). 검증한 것은 **시스템의 엑스트라 동작 성립**이며, "특정 전장 에셋에 엑스트라가 켜져 있음"은 데이터 저작의 몫(Req-166: 특수 전장은 비활성이 정상).
- "끝없는 연장"은 유한 회차(서수 0·2)로 라우팅 무종료 + 활성 시 종료 분기가 Maintenance(연장) 반환을 확인해 대체(엑스트라 구간 종료는 패배 경로로만). 무한 루프 실주행은 불가·불필요.
