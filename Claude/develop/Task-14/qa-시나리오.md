# Task-14 QA 시나리오 (재실행 가능 자동화 스크립트)

> 대상: 정비 페이즈 전투 준비 행동 보장(그룹 A-1) + 다음 웨이브 프리뷰(그룹 A-2).
> 도구: qa_index/qa_call/qa_await + Unity MCP `execute_code`(라이브 play-mode 상태 직접 관측)·`manage_editor`(Play 제어)·`Screenshot`.
> 완료 정의(작업.md 체크리스트): ① 정비 중 준비행동(소환/배치/교체/합성)이 전투 시작 전까지 허용, ② 정비에서 다음 웨이브 프리뷰(종류·수량·총 마릿수) 확인 + 실제 다음 전투 웨이브와 정합.

## 실행 모델
- Unity 에디터 배타 점유(다른 멤버 run_tests 동시 금지). Play 진입/종료는 `manage_editor{play/stop}`로 QA가 직접.
- 종료 시 Play 반납(`manage_editor{stop}`).

## 스텝 시퀀스

### S0. 클린 베이스라인
1. `manage_editor{stop}` → `manage_editor{play}` (정비 페이즈 진입, 신규 play 세션).
2. `GetBattleState` → phase=Maintenance, round(=RoundIndex)=1, mana=1000, placementLimit=3 기대.
   - 주의: 에디트 모드에서도 QA 커맨드가 기본값(round=0,mana=0)을 반환하므로 play 진입 후 값(mana=1000 등)으로 실제 진입 확인.

### S1. A-2 프리뷰 캡처 (정비, 상태 변경 전에 먼저)
`execute_code`로 라이브 관측(프리뷰 커맨드는 qa-spec 미수록 → execute_code 보완):
```
RoundManager.Instance.RoundIndex
RoundManager.Instance.GetCurrentRoundData()  // 실제 다음 전투 스폰 소스(RoundAggressorManager도 동일 호출)
new NextWaveCompositionAssembler().Assemble(rd)  // 프리뷰 조립 결과
RoundInfoViewer.totalCountText.text (reflection)  // 실제 표시 텍스트
RoundInfoViewer._previewUnits.Count               // 표시 썸네일 수
Battlefield.Rounds[0..N] 각 spawnEntries 덤프      // 라운드 테이블
```
- `Screenshot` 으로 프리뷰 라벨/썸네일 시각 캡처.

### S2. A-1 정비 준비행동 허용 검증
1. `SummonUnit{slotIndex:0/1/2}` ×3 → summoned:true 기대.
2. `GetBenchState` → occupied=3, instanceId 획득.
3. `PlaceUnit{unitInstanceId, position:{lane,column}}` ×2 → placed:true 기대.
4. `MoveUnit{from,to}`(빈 칸 이동/점유 칸 교환) → moved:true 기대.
5. `execute_code`: `MarketManager.IsMarketAvailable.Value`(=True 기대) · `DefenderFusionManager._isMaintenancePhase`(=True 기대) — 소환/리롤·합성 게이트 개방 확인(합성 기전 자체는 각 기능 소관, 페이즈 게이트만 검증).

### S3. A-2 실제 다음 전투 웨이브 정합 검증
1. `SetTimeScale{0.5}` (전투 창 확대) → `StartCombat`.
2. `qa_await RunUntil{condition:defenderDowned, timeoutMs:11000, freezeOnTrigger:false}` — 비발화 조건을 결정적 타이머로 사용(Ready 3초 + 스폰 2초 경과 지점 착지). ※ phaseEntered(Combat)/summonerDowned 조건은 본 하네스에서 발화 미탐지(타임아웃)로 관측 실패 → 타임홀드 방식으로 보완.
3. `Pause` → `execute_code`: `RoundAggressorManager.Aggressors.Count`(총 스폰 수) · `RemainingAggressorCount`(생존) 직접 관측 = **실제 웨이브 수량**.
4. `Screenshot`(전투 중 실제 침략자).
5. S1의 프리뷰 총 마릿수 vs S3의 실제 스폰 수량 비교 → 정합 판정.

### S4. A-1 전투 중 준비행동 차단(회귀) 검증
전투 진입(프리즈/전투 중) 시점에:
1. `SummonUnit{0}` → summoned:false 기대(차단).
2. `execute_code`: `IsMarketAvailable`=False · `_isMaintenancePhase`=False · `RoundInfoViewer.totalCountText`=""(정비 이탈 시 프리뷰 정리) · `_previewUnits.Count`=0 기대.

### S5. 정리
- `manage_editor{stop}` (Play 반납, is_playing=false 확인).

## 관측 로그
- 상세 관측 원문 → `qa-실행로그.md`.
- 스크린샷 → `QA_Screenshots/qa_20260712_200019_780.png`(정비 프리뷰), `qa_20260712_200221_604.png`(전투 실제 침략자 2).
