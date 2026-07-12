# QA 실행 로그 — Task-11 임무 완수(승리 확정) 판정 및 엑스트라 연장 신호

실행: 2026-07-12 / 대상: DoD①(정규 마지막 클리어 순간 임무 완수 1회 판정 + 확정 클리어 보상 스냅샷 발행) · DoD②(발행 후 비활성 종료 / 활성 비-종료 연장) · DoD③(보상 미설정·정규 0개 fail-loud)
매체: Battle 씬 Play 진입, `execute_code` 로 실제 shipped 코드 직접 호출 + `GlobalEventBus` 구독 캡처 + `RequestStateChange`(public) 라이브 상태머신 구동.

## 환경 스냅샷

```
Battlefield='개성 방어전' normalRounds=5
Reward present=True mana=0 exp=0    ← 보상은 설정됨(비-null), 값은 0/0
기존 OnMissionCompleted 소비자 존재? False (설계상 dangling — 구독 캡처로 관측)
```

## S-1. 발행 내용 (PublishMissionCompleted 반사 호출, 동기 캡처)

```
[발행 내용] count=1 (exp 1) mana=0 exp=0 | Reward와 일치? True
[충실도] 보상 mana=777 exp=88 세팅 후 발행 → 스냅샷 ConfirmedMana=777 ConfirmedExperience=88 | 일치? True
[불변성] 발행 후 원본 mana=999로 변경 → 이미 발행된 스냅샷 ConfirmedMana=777 (여전히 777, 불변)? True
```
- 판정: 정규 소진 판정 시 `OnMissionCompletedEventDto` 를 **1회** 발행하고, 페이로드가 `Battlefield.Reward.mana/experience` 를 그대로 싣는다. 값 스냅샷이라 발행 후 원본 변경에도 확정값 불변(struct 값 복사). **DoD①(발행·보상 확정 스냅샷) 근거.**

## S-2. fail-loud (동기)

```
[fail-loud 보상결손] SO reward=null → throws=True InvalidOperationException=True | 발행 안됨(count==0)? True
[fail-loud 정규0개]  SO rounds=[] → StartRound throws InvalidOperationException? True | rounds 복구=5
[restore] reward present=True rounds=5
```
- 판정: 보상 결손이면 널을 확정값으로 성공 전파하지 않고 `InvalidOperationException` 으로 즉시 중단(미발행). 정규 라운드 0개면 `StartRound` 이 즉시 예외. **DoD③(잘못된 구성 fail-loud) PASS.**

## S-3. 게이트/분기 (라이브 async, End→전이 실제 구동)

발행 캡처는 `GlobalEventBus` 구독(PlayerPrefs 크로스콜 싱크), `endPhaseDuration=0.05`, `RoundIndex` 백킹필드 세팅 후 `RequestStateChange(End)`.

### 2c — 정규 마지막 경계(RoundIndex=4=normalCount-1) + 엑스트라 활성
```
isPaused=False frameCount=19399
임무완수 발행 count=1 (기대 1) | CurrentState=Maintenance (기대 Maintenance) | RoundIndex=5 (기대 5)
=> 정규 마지막 클리어 순간 임무완수 1회 발행 + 비-종료 연장? True
```

### 2a — 정규 마지막 경계 + 엑스트라 비활성
```
임무완수 발행 count=1 (기대 1) | CurrentState=BattleWin (기대 BattleWin: 종료) | RoundIndex=4
=> 정규 마지막 클리어 순간 임무완수 1회 발행 + 비활성 종료? True
```

### 2b — 엑스트라 서수0(RoundIndex=5=normalCount) + 엑스트라 활성 (정상 완결)
```
frameCount=61592 isPaused=False
임무완수 발행 count=0 (기대 0: 엑스트라 중 재발행 없음) | CurrentState=Maintenance (기대 Maintenance: 연장)
=> 엑스트라 연장 중 임무완수 재발행 안 됨 + 비-종료 연장? True
```

- 판정:
  - 임무 완수 발행은 **정규 마지막과 정확히 일치(RoundIndex==normalCount-1)** 하는 순간에만(2a·2c count=1), 엑스트라 연장 중(RoundIndex≥normalCount)에는 재발행되지 않음(2b count=0) → **정규 소진 시 1회**. **DoD①(1회 판정) PASS.**
  - 발행 후 분기: 엑스트라 비활성이면 `BattleWin`(종료, 2a), 활성이면 `Maintenance`(비-종료 연장, 2c·2b) + RoundIndex 엑스트라 진입. **DoD②(비활성 종료 / 활성 연장) PASS.**

### 시행착오 노트
- 2b 초회는 `EditorApplication.isPaused=True`(조용한 pause, frameCount=2) 로 `UniTask.Delay` 가 안 흘러 async 미완결 → 이어진 2c 재무장이 그 async 를 취소해 count=0 이 **미실행 결과(무효)** 였음. `isPaused=false` 해제(frameCount 진행 재개) 후 2b 를 재구동해 정상 완결 확인.

## 정리

- Play 종료(`is_playing=false`·`is_paused=false` 확인).
- 구독 핸들러 제거(리플렉션으로 `GlobalEventBus.Handlers` 엔트리 삭제 — 설계상 다른 소비자 없음, consumerCleared=True), PlayerPrefs 싱크(`qa_mc`·`qa_mc_mana`) 삭제.
- ExtraRounds SO 원복(enabled=False, base=0, growth=1.5, baseRound.entries=0), endPhaseDuration=3, RoundIndex=1.

## 결론

- DoD① / DoD② / DoD③ — **전부 통과**. 지적 0건.
- 비고: 임무 완수 이벤트 소비자 부재(설계상)·엑스트라 활성 authored 전장 부재로, 발행 관측은 GlobalEventBus 구독 캡처, 활성 경로는 런타임 config 주입으로 실제 코드 경로를 구동해 검증. 코드 동작 성립 확인.
