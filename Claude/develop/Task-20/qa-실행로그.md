# Task-20 — QA 실행 로그 (관측 스냅샷 원문)

- 실행 일시: 2026-07-17 · Unity `Tatica Defence@70cf0f5e`(6000.4.5f1), 씬 Battle.unity
- Play: MCP `manage_editor{play}` → 검증 → `{stop}`(종료 시 is_playing=false, is_paused=false 확인)
- 운영: 전투가 MCP 왕복보다 빠르게 종결 + isPaused 잔류 관찰 → QA `Step` 홀드 + 실 이벤트 주입으로 결정적 검증(시나리오 참조).

---

## 스텝 2 — 베이스라인(정비)
```
RAM=True UI=True RoundInfoViewer=True
UI.aggressorManager set=True displayRoot set=True remainingCountText set=True
[S6] UI.displayRoot.activeSelf(pre-combat)=False
[S4] RAM.RemainingWaveAggressorCount.Value(pre-combat)=0
spawnEntries count=1 perEntryCount=[2,] rawTotal(=preview TotalCount)=2 effectiveSpawnTotal(min cap4)=2
guard prediction: raw==eff? True -> NO LogError (정상데이터)
RoundInfoViewer.totalCountText='총 2마리'
```
판정: UI 배선 완비, S6 미노출, RxValue 0, 웨이브 총량 2(=프리뷰 '총 2마리'와 동일 출처), 가드 오탐 없음 예측. ✅

## 스텝 3 — 전투 진입(StartCombat → Step{3} 홀드)
```
phase=Combat isPaused=False timeScale=0(Step 홀드)
listCount=0 _waveTotal=2 _defeated=0
[S6]displayRoot=True [S4]RxValue=2 [S5]text='남은 침략자 수: 2'
콘솔 error(RoundAggressorManager 필터)=0  ← 가드 오탐 없음
```
판정: 전투 진입 시 HUD **노출(S6)** + 초기값 **'남은 침략자 수: 2'(S5)** = 웨이브 총량(S4) = 프리뷰 예고 2. 가드 침묵. ✅
채증: `QA_Screenshots/qa_20260717_063307_850.png` — 우상단 '남은 침략자 수: 2' + 침략자 2기.

## 스텝 4 — 감소→0 (실 처치 이벤트 주입, 홀드 중)
```
BEFORE:        RxValue=2 text='남은 침략자 수: 2'
AFTER kill#1:  RxValue=1 text='남은 침략자 수: 1' _defeated=1
AFTER kill#2:  RxValue=0 text='남은 침략자 수: 0' _defeated=2
```
- 주입 이벤트 = `AggressorDefeatedEventDto`(Aggressor.OnDown이 발행하는 실 처치 이벤트) — 실 프로덕션 경로(event→RAM.OnAggressorDefeated→RxValue=총량−처치→UI.OnChange→UpdateText).
- **listCount=0(침략자 미스폰) 상태에서 카운트가 총량 2 유지 후 처치 이벤트에만 감소** → 스폰 시차 무관 단조 감소('늦은 스폰 상황에서도') 입증.
판정: DoD-S4(관측 표면 통지·단조) + DoD-S5(텍스트 정확 갱신, 0=전멸 도달) ✅.
채증: `QA_Screenshots/qa_20260717_064018_791.png` — 우상단 '남은 침략자 수: 0'.

## 스텝 5 — 생명주기 이탈(S6) + 리셋(S4)
```
(Resume 후 전투 종결 → ) phase=Maintenance
[S6-exit]displayRoot.active=False  [S4-reset]RxValue=0 _waveTotal=0 _defeated=0
```
판정: 전투 이탈 시 HUD **미노출(S6)** + 관측 표면 **0 리셋(S4)**. ✅
(참고: displayRoot 하위 text는 '…0' 잔류하나 패널이 숨겨져 비가시 — 재진입 시 UpdateText 갱신, 설계상 텍스트 클리어 요구 없음.)

## 스텝 6 — 회귀/가드 종합
```
콘솔 error(전체) = 0 (게임 코드 에러 없음, MCP 연결 로그만)
콘솔 'RoundAggressorManager' 필터 = 0  → 탐지 가드 세션 내 오탐(false LogError) 0
```
판정: 회귀 없음, 가드 정상 데이터 오탐 없음. ✅

## 스텝 7 — 정리
```
isPaused=false, timeScale=1 복원 → manage_editor{stop}
editor_state: is_playing=false, is_paused=false, idle
```

## 미검증/보류 (조용한 스킵 아님 — 명시)
- **탐지 가드 양성 발화(count>4 데이터에서 LogError 실제 발생)**: 정상 데이터 오탐 없음은 라이브 확인. 양성 발화는 SO 스폰데이터를 상한 초과로 변조해야 재현 가능 → 에셋 영구 변조 위험이 있어 라이브 미수행. 가드 로직은 코드 자명(`if(_waveTotal != effectiveSpawnTotal) Debug.LogError`)하며 dispatch 요지 ④는 '정상 데이터 오탐 없음'이라 충족. 필요 시 test 멤버 EditMode 단위테스트 영역.
