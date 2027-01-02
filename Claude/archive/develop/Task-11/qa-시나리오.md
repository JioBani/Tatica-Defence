# QA 시나리오 — Task-11 임무 완수(승리 확정) 판정 및 엑스트라 연장 신호

> 재실행 가능한 라이브 검증 절차. Battle 씬 Play 진입 전제.
> DoD: ①정규 마지막 클리어 순간 임무 완수(승리 확정) **1회** 판정 + 확정 클리어 보상 스냅샷 발행 / ②발행 후 엑스트라 비활성이면 종료(BattleWin)·활성이면 비-종료 연장 / ③보상 미설정·정규 0개 등 잘못된 구성 fail-loud.

## 환경 / 제약

- 검증 대상 이벤트 `OnMissionCompletedEventDto`(struct, `ConfirmedMana`/`ConfirmedExperience` 값 스냅샷)는 **소비자가 없음(설계상 dangling)** → 발행 관측은 QA 커맨드로 불가. `GlobalEventBus`(static `Handlers` dict)에 구독을 걸어 캡처.
- 발행 지점은 `RoundManager.WaitAndTransitionToMaintenance`(private async, `End` 진입 + `endPhaseDuration` 지연 후) 내부: `if (RoundIndex == normalRoundCount-1) PublishMissionCompleted();`. 게이트가 **정확 일치**라 정규 소진 시 1회, 엑스트라 중(RoundIndex ≥ normalCount) 미발행.
- 엑스트라 활성 authored 전장·주입 QA 커맨드 없음 → Task-7 처럼 `execute_code` 로 `ExtraRounds`(SO) 런타임 주입. **SO 는 Play 종료 후에도 변경 잔존** → try/finally + 알려진 상수 원복.
- `execute_code` 는 one-shot 동기라 async 완료를 한 호출에서 못 기다림 → `endPhaseDuration` 리플렉션 축소(0.05s) + "무장→판독" 2호출 체이닝(Task-7 패턴).

## 스텝

### S-1. 발행 내용 (동기, 단일 호출)
`GlobalEventBus.Subscribe` 로 캡처 핸들러 등록 → private `PublishMissionCompleted()` 반사 호출:
- 발행 count==1, `ConfirmedMana/Experience == Battlefield.Reward.mana/experience`.
- 충실도: 보상 mana=777/exp=88 세팅 후 발행 → 스냅샷 777/88. 발행 후 원본을 999로 바꿔도 이미 발행된 스냅샷 불변(struct 값 복사).

### S-2. fail-loud (동기, 단일 호출)
- 보상 결손: SO private `reward` 필드=null → `PublishMissionCompleted` 이 `InvalidOperationException`(reflection inner) + 미발행. 복구.
- 정규 0개: SO private `rounds` 필드=빈 리스트 → `StartRound()` 이 `InvalidOperationException`. 복구.

### S-3. 게이트/분기 (라이브 async, 무장→판독 체이닝)
`endPhaseDuration=0.05`, `RoundIndex` 백킹필드 세팅 후 `RequestStateChange(End)` → async 완결 후 발행 count·CurrentState 판독:
- **2a** 정규 마지막 경계(`RoundIndex=normalCount-1`) + 엑스트라 **비활성**: count==1(발행) + `BattleWin`(종료).
- **2b** 엑스트라 서수0(`RoundIndex=normalCount`) + 엑스트라 활성: count==0(**재발행 없음**) + `Maintenance`(연장).
- **2c** 정규 마지막 경계 + 엑스트라 **활성**: count==1(발행) + `Maintenance`(**비-종료 연장**) + RoundIndex→normalCount.

> 주의(시행착오): async 는 `EditorApplication.isPaused=true`(조용한 pause)면 `UniTask.Delay` 가 안 흐른다 → 판독 전 `isPaused`/`frameCount` 확인, pause 면 해제. (이번에 2b 초회가 pause 로 미완결→2c 재무장에 취소되어 무효 → unpause 후 2b 재구동.)

## 판정 매핑

| DoD | 방법 | 결과(2026-07-12) |
|-----|------|------|
| ① 임무 완수 1회 판정 + 확정 보상 스냅샷 | S-1 발행내용 + S-3(2a/2c 발행 1, 2b 미발행) | PASS |
| ② 발행 후 비활성 종료 / 활성 연장 | S-3 (2a BattleWin, 2b·2c Maintenance) | PASS |
| ③ 보상 미설정·정규 0개 fail-loud | S-2 (둘 다 InvalidOperationException) | PASS |

## 정리

- 구독 핸들러 리플렉션 제거(Handlers 엔트리 삭제, 설계상 다른 소비자 없음) + PlayerPrefs 싱크 삭제 + ExtraRounds SO 원복(enabled=false/base=0/growth=1.5/baseRound 비움) + endPhaseDuration=3·RoundIndex 복구 + Play 종료.

## 관측면 한계 / 보완

- 임무 완수 이벤트는 소비자 0(설계상) → 발행 관측 QA 커맨드 없음. GlobalEventBus 구독 캡처로 보완(실제 발행 경로 그대로). → 개선점: 발행 관측용 QA 훅.
- 엑스트라 활성 authored 전장 부재 → 런타임 config 주입으로 실제 코드 경로 구동(코드 동작 성립 검증). 특정 전장 에셋 엑스트라 on 은 데이터 저작 몫.
