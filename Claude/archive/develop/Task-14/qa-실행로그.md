# Task-14 QA 실행 로그 (관측 스냅샷 원문)

> 실행: 2026-07-12. Play 세션 다회(클린 재기동). Unity 단독 점유(다른 멤버 run_tests 미동시).
> 판정 근거가 되는 관측 원문 보존. 세션 메시지는 요약+본 로그 참조.

## 라운드 테이블 (Battlefield.Rounds, 라이브 덤프)
```
RoundIndex(첫 정비)=1  NormalRoundCount=5
rounds[0] total=7 : 공뇽 x2 (star1, t2s), 공뇽 x3 (star1, t2s), 공뇽 x2 (star2, t2s)
rounds[1] total=2 : 공뇽 x2 (star1, t2s)
rounds[2] total=2 : 공뇽 x2 (star1, t2s)
rounds[3] total=2 : 공뇽 x2 (star1, t2s)
rounds[4] total=2 : 공뇽 x2 (star1, t2s)
```
- `GetBattleState.round` == `RoundManager.RoundIndex` (QaApi.cs:57).
- 프리뷰/실제 스폰 모두 `GetCurrentRoundData()` = `rounds[RoundIndex]` 사용(RoundInfoViewer.cs:83, RoundAggressorManager.cs:157).
- RoundIndex 증분은 **Maintenance 진입 콜백**에서(RoundManager.cs:133) — 한 정비→전투 사이클 동안 RoundIndex 불변. 첫 정비 진입 시 0→1 증분되어 rounds[0]은 실제 전투에서 스폰되지 않음(첫 전투=rounds[1]).

## S1. A-2 프리뷰 캡처 (첫 정비, RoundIndex=1) — 라이브
```
Phase=Maintenance RoundIndex=1 timeScale=1
GetCurrentRoundData(rounds[1]) = 실제 다음 전투 스폰 소스, total=2 (공뇽 x2 s1)
assembler.Assemble(rounds[1]).TotalCount = 2   (조립 계층은 GetCurrentRoundData에 대해 정확)
displayed RoundInfoViewer.totalCountText = "총 7마리"   ← rounds[0] 기준
_previewUnits.Count = 2   (공뇽 s1 x5, s2 x2 = 7 → 표시 썸네일/총계는 rounds[0]에 대해 자기정합)
```
- 스크린샷: `QA_Screenshots/qa_20260712_200019_780.png` (라벨 "총 7마리" + 썸네일).
- **핵심 불일치**: 표시 프리뷰=rounds[0](7). 그러나 이 정비 다음 전투가 스폰하는 것은 GetCurrentRoundData=rounds[1](2). → 프리뷰가 다른(선행/미전투) 웨이브를 표시.

### 근본 원인 (리스너 순서)
- RoundManager는 자기 자신을 리스너로 등록(RoundManager.cs:89), RoundInfoViewer도 등록(RoundInfoViewer.cs:45).
- 실측상 Maintenance 진입 시 `RoundInfoViewer.ShowRoundInfo()`(GetCurrentRoundData 읽기)가 `RoundManager.IncrementRoundIndex()`보다 **먼저** 실행됨 → 프리뷰가 **증분 전** 인덱스(직전 라운드/초기 rounds[0])를 읽음.
- rounds[1..4]가 전부 동일(공뇽 x2)이라 총계가 우연히 "2"로 일치해 **마스킹**됨. rounds[0]→[1] 전이(7 vs 2)에서만 노출.
- 이 타이밍은 Task-14가 바꾸지 않음(선존 로직). 구현-스모크메모.md 46행이 이미 "QA 실기 확인 권장"으로 이관.

## S2. A-1 정비 준비행동 허용 — 라이브
```
SummonUnit{0} → summoned:true
SummonUnit{1} → summoned:true
SummonUnit{2} → summoned:true
GetBenchState → occupied:3 (석궁병 -133402, 치료사 -133486, 석궁병 -133570)
PlaceUnit(-133402, lane0col0) → placed:true
PlaceUnit(-133486, lane0col1) → placed:true
MoveUnit(lane0col0 → lane0col2) → moved:true   (빈 칸 이동)
execute_code: MarketManager.IsMarketAvailable.Value = True
execute_code: DefenderFusionManager._isMaintenancePhase = True
```
- 판정: 정비 페이즈 동안 소환/배치/이동(교체) 라이브 성공 + 소환·합성 게이트 개방(True). ✓ 허용 보장 성립.
- 합성(3매칭) 기전 자체는 각 기능 소관·범위 밖 → 페이즈 게이트(_isMaintenancePhase=True) 개방으로 페이즈 레벨 허용 확인.

## S3. A-2 실제 다음 전투 웨이브 정합 — 라이브
- 방어 3기 배치(창술사 lane0col4, 궁수 lane1col4, 궁수 lane2col4)로 전투 창 확대.
- SetTimeScale{0.5} → StartCombat → RunUntil(defenderDowned, 11000ms, freeze:false) 타임홀드 → Pause.
```
Phase=Combat RoundIndex=1 timeScale=0
RoundAggressorState=Spawned
ACTUAL WAVE Aggressors.Count(총 스폰) = 2
RemainingAggressorCount(생존) = 2
  aggr[0] Aggressor(Clone) active=True pos=(-0.04, 0.00)
  aggr[1] Aggressor(Clone) active=True pos=(-0.40, 3.00)
```
- 스크린샷: `QA_Screenshots/qa_20260712_200221_604.png` (전투 중 실제 침략자 2기).
- **정합 판정**: 프리뷰 표시=**7마리**(rounds[0]) vs 실제 다음 전투 스폰=**2마리**(rounds[1]). → **불일치 확정**.

### 관측 하네스 특이사항(투명 기록)
- `RunUntil{phaseEntered:Combat}` 및 `{summonerDowned}` 조건이 본 세션에서 반복 타임아웃(triggered:false) — 전투가 매우 빠르게(스폰~1초 내 RoundLose) 진행되어 엣지 프리즈 포착 실패. 방어 미배치 사이클은 목숨 3→2→...→BattleLose로 소진 확인(실전투 발생 증거).
- 이에 비발화 조건 타임홀드 + 방어 배치로 전투 창을 확대해 `RoundAggressorManager.Aggressors.Count`로 **직접** 실측(라이브 play-mode 상태). qa 엔드포인트 부족분을 execute_code로 보완(조용한 스킵 아님).

## S4. A-1 전투 중 준비행동 차단(회귀) — 라이브
```
(전투 진입 프리즈 시점)
Phase=Combat RoundIndex=1
SummonUnit{0} → summoned:false          (차단)
IsMarketAvailable = False               (소환/리롤 잠금)
_isMaintenancePhase = False             (합성 잠금)
RoundInfoViewer.totalCountText = ""     (정비 이탈 시 프리뷰 정리)
_previewUnits.Count = 0                 (썸네일 정리)
```
- 판정: 전투 시작과 함께 준비행동 차단 + 프리뷰 정리. ✓ 선행 페이즈 규칙 회귀 없음.

## S5. 정리
- `manage_editor{stop}` → Exited play mode. Play 반납 완료.

## 종합 판정
| 항목 | DoD | 결과 |
|------|-----|------|
| A-1 정비 준비행동 허용(소환/배치/교체) | 체크리스트 ① | PASS (라이브 성공 + 게이트 True) |
| A-1 전투 중 차단·프리뷰 정리(회귀) | 선행 규칙 유지 | PASS (차단·정리 확인) |
| A-2 프리뷰 표시·총 마릿수(자기정합) | 체크리스트 ② 표시 | PASS (표시·정리·assembler 정확) |
| A-2 프리뷰 ↔ 실제 다음 전투 웨이브 정합 | 체크리스트 ② 정합 | **FAIL** (프리뷰 7 vs 실제 2, 오프바이원) |

## 부가(참고) — 잠재 정합 리스크(현 데이터 미노출)
- assembler는 `entry.count`를 **무캡** 합산(NextWaveCompositionAssembler.cs:47)하나, 실제 스폰은 엔트리당 `MaxSpawnCountPerEntry=4`로 캡(RoundAggressorManager.cs:188).
- 단일 스폰 엔트리 count>4인 웨이브가 생기면 프리뷰 총 마릿수·썸네일 수량이 실제 스폰보다 과다 표기. 현 라운드 데이터는 엔트리 최대 3이라 미노출. Task-19 상세창도 동일 조립 계층 소비 → 확장 전 인지 필요.

---

# 재QA (QA-1 수정 검증) — 2026-07-12

> impl 수정: RoundManager `AdvanceRoundIndexForMaintenance()` — 정비 진입 3경로(초기 StartRound·End→정비·RoundLose→재도전) 모두 회차 증분을 리스너 통지 '전'으로 이동. _isRetry 스킵 보존. StateBaseController 무변경.
> 검증 불변식: 각 정비에서 `displayed totalCountText == assembler(GetCurrentRoundData()).TotalCount == 실제 전투 스폰 수`. (rounds[1..4]가 전부 공뇽 x2로 동일해 총계만으론 마스킹되므로, displayed==assembler(GCRD) 동치를 판별자로 사용.)

## R1. 첫 정비 (오프바이원 해소) — 라이브
```
Phase=Maintenance RoundIndex=1
GetCurrentRoundData(rounds[1]) rawTotal=2  assembler.TotalCount=2
displayed="총 2마리"  _previewUnits.Count=1
INVARIANT displayed==assembler(GCRD) -> True
```
- 수정 전 "총 7마리"(rounds[0]) → 수정 후 "총 2마리"(rounds[1]). **오프바이원 해소** ✓
- 실제 전투 스폰(방어 배치 후 라이브): `RoundAggressorManager.Aggressors.Count=2`(lane0,lane2). 프리뷰 2 == 실제 2 정합 ✓

## R2. 진행(승리→다음 라운드) — 라이브
- 방어 3기(창술사 lane0·치료사 lane1,2 col3)로 rounds[1] 처치 → 승리 → 다음 정비.
```
Phase=Maintenance RoundIndex=2  (1→2 증분)
GetCurrentRoundData(rounds[2]) assembler.TotalCount=2
displayed="총 2마리"
INVARIANT displayed==assembler(GCRD) -> True
```
- 라운드 넘어가도 프리뷰=현재(곧 싸울) 회차 정합 유지 ✓. IsMarketAvailable=True(정비 준비행동 재개) ✓

## R3. 재도전(RoundLose→같은 라운드) — 라이브
- 방어 전량 SellUnit(sold:true) → 무방비 StartCombat → RoundLose.
```
Phase=Maintenance RoundIndex=2  (재도전 — 증분 스킵, 유지)
livesLeft: 3→2 (RoundLose 확인)
assembler(GCRD rounds[2]).TotalCount=2  displayed="총 2마리"
INVARIANT displayed==assembler(GCRD) -> True
```
- 재도전 시 같은 라운드 재플레이·프리뷰도 그 라운드 유지 ✓ (_isRetry 스킵 정상)

## R4. 마켓 수입 부작용 — 라이브
- mana 추이: R1 정비 1000 → (소환 3, 997) → 승리 → R2 정비 1006 → 재도전 정비 1018.
- 회차 증분 타이밍 변경 후에도 정비마다 수입 정상 가산(양수·단조·에러 0). 부작용 없음 ✓

## 참고 항목(무캡 합산 vs 스폰 4캡) — 코드 확인
- `NextWaveCompositionAssembler.cs:42~47` 명시 주석 가드 추가 확인: 원시 수량 합산이 스폰 상한 미반영임을 명시하고, 초과 데이터 발생 시 '실효 스폰 수' 단일 출처와 정합 의무 명기(상한 로직 표시 레이어 복제 금지). 코드 변경 없음(현 데이터 무증상) — planner (b) 준수 ✓

## 관측 하네스 특이사항(투명 기록)
- 이번 세션 `qa_await`(blocking hold-open, RunUntil) 호출이 MCP 브릿지 "Timeout receiving Unity response"로 반복 실패. 그 여파로 `EditorApplication.isPaused=True`가 잔류해 Ready 페이즈가 진행 정지 → `execute_code`로 `isPaused=false` 복구 후 재개(라이브 관측 지속). 이후 검증은 sync `qa_call`+`execute_code`만 사용. Task-14 코드와 무관한 하네스/브릿지 현상.

## 재QA 종합
| 항목 | 결과 |
|------|------|
| R1 첫 정비 오프바이원 해소(프리뷰=실제 스폰) | PASS |
| R2 라운드 진행 시 프리뷰 정합 유지 | PASS |
| R3 재도전 시 같은 라운드 유지·정합 | PASS |
| R4 회차 증분 타이밍 변경 마켓 수입 부작용 | PASS(부작용 없음) |
| 참고 assembler 주석 가드 | PASS(주석 확인) |
| A-1 정비 준비행동 허용/전투 차단(회귀) | PASS(유지) |

→ **QA-1 해소 확인. 신규 지적 0건. 전체 통과.**
