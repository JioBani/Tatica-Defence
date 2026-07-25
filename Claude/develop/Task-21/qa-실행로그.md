# Task-21 — QA 실행 로그 (관측 스냅샷 원문)

- 실행 일시: 2026-07-25 · Unity `Tatica Defence@70cf0f5e`(6000.4.5f1), 씬 Battle.unity
- Play: `manage_editor{play}` → 검증 → `{stop}`(종료 시 is_playing=false, is_paused=false 확인). 전투 불필요(정비 단독).

---

## 스텝 2 — 베이스라인 (S1·S2)
```
phase=Maintenance isPaused=False  RoundManager.RoundIndex=1
Mana=1000  NextRoundIncomeEstimate=9
baseManaPerRound=[0,1000,6,7,8,9,10,11,12,13,14,15,...15] len=31
interest params: per=10 step=1 max=3
EXPECTED estimate = base(RoundIndex+1=2)=6 + interest(min(1000/10,3)=3)=3 = 9  | match=True
UI.incomeEstimateText='다음 수입 +9' (expect '다음 수입 +9')  | match=True
UI.marketManager set=True incomeEstimateText set=True IsOpen=True
```
판정: [S1] 예상치=base(다음인덱스)+이자 산식 정확(연승/연패 미포함) / [S2] 터미널에 '다음 수입 +{n}' 표시·배선 완비. ✅

## 스텝 3 — 실시간 갱신 (S3, RoundManager.Instance 의존 recalc 라이브 구동)
```
orig Mana=1000 (이자 maxed). Mana.Value 변경 → 즉시 estimate+UI 갱신:
  Mana=5    -> estimate=6 (base6+이자0) UI='다음 수입 +6'  match=True
  Mana=15   -> estimate=7 (base6+이자1) UI='다음 수입 +7'  match=True
  Mana=25   -> estimate=8 (base6+이자2) UI='다음 수입 +8'  match=True
  Mana=35   -> estimate=9 (base6+이자3) UI='다음 수입 +9'  match=True
  Mana=1000 -> estimate=9 (base6+이자3 max) UI='다음 수입 +9'  match=True
restored Mana=1000 estimate=9 UI='다음 수입 +9'
```
판정: [S3] 보유 마나 변화마다 예상치 재계산(이자 0/1/2/3 경계 정확) + UI 텍스트 실시간 갱신. 재계산 경로가 `RoundManager.Instance.RoundIndex`를 읽는 부분(test 미커버)을 실 RxValue 구동으로 라이브 검증. ✅

## 스텝 4 — 예상치=실제지급 (S1 경계, 동일 함수 공유)
```
RoundIndex=1 Mana=1000  estimate(RxValue)=9
ComputeRoundStartIncome(RoundIndex+1=2)=9  -> estimate==compute(idx+1)? True
GetRoundStartIncome() [실제 지급 entry, RoundIndex]=1003 == ComputeRoundStartIncome(RoundIndex=1)=1003? True
```
판정: 예상치·실제지급 모두 private `ComputeRoundStartIncome`→`ManaIncomeConfig.GetRoundStartIncome` 동일 경로 공유, 인덱스만 +1 차이. 승리진행 시 다음회차 실제지급=ComputeRoundStartIncome(2)=9=예상치. streak 0 하드코딩(연승/연패 미포함) — 산식 갈라짐 원천 차단. ✅

## 스텝 5 — 표시 위치 (S2 시각)
```
incomeEstimateText: BL=(1653.75,94.50) TR=(1788.75,162.00) text='다음 수입 +9'
manaText:           BL=(1653.75,22.50) TR=(1788.75,90.00) text='1000 MANA'
Screen=1800x810, 두 텍스트 동일 parent(Market), income sibIndex=6 / mana sibIndex=5
```
판정: 예상치 텍스트가 현재 마나 텍스트와 **동일 x·바로 위**에 배치된 페어(상호 미겹침) — 설계 OQ-2(현재 마나 근처 페어) 정합. 채증: `QA_Screenshots/qa_20260725_124016_273.png`, `Assets/Screenshots/Task21_terminal_income_estimate.png`(고해상 '다음 수입 +9' 가독). ✅
(관측 note: 예상치 텍스트가 재스캔 버튼 하단과 근접 — 정확한 간격/시각 폴리시는 설계 OQ-1/OQ-2상 '디자인 몫'. 기능/가독 문제 아님.)

## 스텝 6 — 회귀
```
콘솔 error = 0 (게임 코드 에러 없음, MCP 연결 로그만)
```
판정: 회귀 없음. ✅

## 스텝 7 — 정리
```
Mana 1000 복원, isPaused=false, timeScale=1 → manage_editor{stop}
editor_state: is_playing=false, is_paused=false, idle, external_changes_dirty=false
```

## 참고 (라운드-인덱스 전환 트리거·재도전 이월)
- S3의 두 번째 트리거(라운드 인덱스 전환 시 OnRoundStart→Recalculate)는 예상치가 항상 RoundIndex+1을 반영함을 베이스라인에서 확인(정합). 라운드 실제 전환 라이브 관측은 전투 승리진행 필요(전투 라운드 흐름은 Task-20에서 fast·RoundLose 재시도 특성 확인) → 코드 배선 + 베이스라인 정합으로 갈음.
- 재도전-대기 구간 예상치 오차(OQ-7)는 설계상 이월(문서화 불변식). 재도전-대기 시 터미널이 닫혀 예상치 관측 불가 → 관측 가능한 모든 상태(정비)에서 정확. 본 QA 범위 밖(설계 기결 이월).
