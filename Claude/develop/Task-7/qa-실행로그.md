# QA 실행 로그 — Task-7 정규·엑스트라 라운드 구성 및 자동 연장

실행: 2026-07-12 / 대상: DoD①(정규+엑스트라 구성·정규 클리어 후 무입력 자동 연장) · DoD②(비활성 즉시 종료) · DoD③(엑스트라 회차별 난이도 복리 상승·스탯 배수)
매체: Battle 씬 Play 진입, `execute_code` 로 실제 shipped 코드 직접 호출 + `RequestStateChange`(public)로 라이브 상태머신 구동.

## 환경 스냅샷 (Play 진입 직후)

```
isPlaying=True
RoundManager: RoundIndex=1 CurrentState=Maintenance CurrentExtraOrdinal=-1
Battlefield: name='개성 방어전' type=Normal normalRounds=5
ExtraRounds: enabled=False baseDifficultyPercent=0 growthPerRound=1.5
ExtraRounds.baseRound.spawnEntries.Count=0
Rounds[0].spawnEntries.Count=3 firstAggressor=공뇽
```
- 현행 전장은 **엑스트라 비활성**(main 경고와 일치) → DoD② 직접 검증 가능. DoD①③은 런타임 주입 보완.

## S-A. DoD③ 산식 (ExtraRoundDifficultyScaler, 순수 호출)

```
config1(base0,growth1.5):  n0=0.0000 n1=0.5000 n2=1.2500 n3=2.3750 n4=4.0625  (모두 exp 일치) monotonic=True
config2(base0.3,growth2):  n0=0.3000 n1=1.6000 n2=4.2000 n3=9.4000 n4=19.8000 (모두 exp 일치) monotonic=True
compound(config2): delta0->1=1.300 delta1->2=2.600 delta2->3=5.200 accelerating=True
guard: neg-ordinal→ArgOutOfRange OK / growth<=1→ArgOutOfRange OK / null-config→ArgNull OK
```
- 판정: 배수 = `(1+base)·growth^n − 1` 정확, 단조 증가, 증분 회차마다 가속(**가파른 복리 상승**), 계약 위반 예외로 조용한 실패 없음. **DoD③(산식) PASS.**

## S-B. DoD① 라운드 라우팅 (RoundManager.GetCurrentRoundData / CurrentExtraOrdinal)

```
normalCount=5 ; injected extra.enabled=true, baseRound.entries=3
[RoundIndex=4 정규마지막] CurrentExtraOrdinal=-1 (exp -1) | GetCurrentRoundData==rounds[last]? True
[RoundIndex=5 엑스트라0]  CurrentExtraOrdinal=0  (exp 0)  | GetCurrentRoundData==extra.baseRound? True
[RoundIndex=7 엑스트라2]  CurrentExtraOrdinal=2  (exp 2)  | GetCurrentRoundData==extra.baseRound? True
[엑스트라 활성+baseRound 빈 경우] throws InvalidOperationException? True (조용한 빈라운드 진행 금지)
[restore] extra.enabled=False base=0 growth=1.5 baseRound.entries=0 RoundIndex=1
```
- 판정: 정규 범위는 정규 라운드, 정규 소진 후는 엑스트라 서수(0-기반)로 baseRound 를 **끝없이** 반환. 데이터 결손(빈 baseRound)은 즉시 예외로 드러냄. **DoD①(구성·라우팅) PASS.**

## S-C. DoD③ 난이도 적용 (실제 스폰 침략자 + RoundAggressorManager.ApplyExtraRoundDifficulty)

```
RAM found=True ug=True applyMethod=True genMethod=True loadout=공뇽
[서수0 pct=0.300] MaxHP 10000.0->13000.0 exp13000.0 OK | Atk 100.0->130.0 OK | Health==MaxHP(RecoverFull)? True
[서수2 pct=4.200] MaxHP 10000.0->52000.0 exp52000.0 OK | Atk 100.0->520.0 OK
[회차 상승 ramp] 서수2 MaxHP(52000.0)>서수0(13000.0) & Atk(520.0)>(130.0)? True
[정규 RoundIndex=0 ordinal=-1] MaxHP 10000.0->10000.0 미적용(불변)? True
[restore] extra.enabled=False base=0 growth=1.5 entries=0 RoundIndex=1 despawned=3
```
- 판정: 엑스트라 스폰 침략자의 최대체력·공격력에 회차 배수가 **비율 수정자로 실제 적용**(서수0 ×1.3, 서수2 ×5.2), 회차 오를수록 증가, 최대체력 배수 후 RecoverFullHealth 로 현재체력 정합, 정규 라운드는 미적용. **DoD③(적용) PASS.**

## S-D. DoD② 즉시종료 — 라이브 상태머신 (비활성 현행 전장)

```
armed: RoundIndex=4 (last normal) endDur=0.05 ; forcing End... immediate CurrentState=End
결과: CurrentState=BattleWin (기대 BattleWin) | RoundIndex=4
=> 정규 마지막 클리어 후 즉시 종료(BattleWin)? True
```
- 판정: 엑스트라 비활성 전장에서 정규 마지막 라운드 클리어(End 전이) → 실제 상태머신이 **BattleWin(종료)** 로 전이. **DoD②(비활성 즉시 종료) PASS.**

## S-E. DoD① 자동연장 — 라이브 상태머신 (활성 주입)

```
armed: extra.enabled=true baseRound.entries=3 RoundIndex=4 (last normal) ; forcing End... immediate CurrentState=End
결과: CurrentState=Maintenance (기대 Maintenance, BattleWin 아님) | RoundIndex=5 (기대 5) | CurrentExtraOrdinal=0 (기대 0)
=> 정규 마지막 클리어 후 무입력 자동 연장(종료 안 함, 엑스트라 서수0 진입)? True
GetCurrentRoundData()==extra.baseRound? True
[restore] extra.enabled=False base=0 growth=1.5 baseRound.entries=0 endPhaseDuration=3 RoundIndex=1
```
- 판정: 엑스트라 활성 전장에서 동일 End 전이가 **BattleWin 이 아니라 Maintenance(다음 라운드로 연장)** 로 가고, RoundIndex 가 정규 소진(5)을 넘어 엑스트라 서수 0 으로 진입. 무입력 자동 연장 성립. **DoD①(자동 연장) PASS.**

## 정리

- Play 종료 완료(`is_playing=false` 확인).
- ExtraRounds SO 원복 확인(enabled=False, base=0, growth=1.5, baseRound.entries=0), 런타임(endPhaseDuration=3, RoundIndex) 복구, 스폰 테스트 유닛 3기 despawn.

## 결론

- DoD① / DoD② / DoD③ — **전부 통과**. 지적 0건.
- 비고: 엑스트라 활성 authored 전장·주입 QA 커맨드 부재로 활성 경로(①③)는 런타임 config 주입으로 실제 코드 경로를 구동해 검증. 데이터 저작(특정 전장에 엑스트라 on) 자체는 QA 범위 밖(Req-166: 특수 전장 비활성이 정상). main 에 보고함.
