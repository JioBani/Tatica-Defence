# Task-13 — QA 실행 로그 (관측 스냅샷 원문)

- 실행 일시: 2026-07-25 · Unity `Tatica Defence@70cf0f5e`(6000.4.5f1), 씬 Battle.unity
- Play: `manage_editor{play}` → 검증 → `{stop}`(종료 시 is_playing=false, is_paused=false 확인). 정비 단독(전투 불필요). git 씬-revert 미사용.

---

## 스텝 2 — 베이스라인 (S1·S2·DD-3)
```
phase=Maintenance isPaused=False
[data] RoundIndex=1  Battlefield.Rounds.Count=5  IsExtraRoundActive=False
[S1/S3] counterRoot set=True activeSelf=True activeInHier=True
[S1] counterText='1/5' (expect '1/5')
[S3] counterRoot name='Round Counter' parent=Canvas -> under roundPanel? False
     SwitchViewManager.roundPanel='Temp Round Info'(적진영프리뷰)
[DD-3] SwitchViewManager.roundText 제거? hasRoundText=False
```
판정: [S1] 현재/전체 '1/5' 표시 / [S2] 전체 5=Battlefield.Rounds.Count / [S3구조] 카운터가 roundPanel과 독립(Canvas 직속) / [DD-3] SwitchViewManager 카운터 책임 제거. ✅

## 스텝 3 — 뷰 종속 해제 (S3, 핵심)
```
[초기]        counterRoot.active=True '1/5' | roundPanel.active=True  isEnemyView=False
[SwitchView#1] counterRoot.active=True '1/5' | roundPanel.active=True  isEnemyView=True
[SwitchView#2] counterRoot.active=True '1/5' | roundPanel.active=False isEnemyView=False
[SwitchView#3] counterRoot.active=True '1/5' | roundPanel.active=True  isEnemyView=True
```
판정: 적 진영 뷰 전환 토글 전 구간에서 **counterRoot.active 상시 True**(roundPanel은 뷰 따라 토글). 카운터 가시성이 뷰 전환과 완전 독립 — 오구현(뷰 종속) 정정 확인. ✅ (DoD-S3 핵심, test 미커버분)
채증: `QA_Screenshots/qa_20260725_134111_536.png`(적진영 뷰), `Assets/Screenshots/Task13_round_counter_defender_view.png`(아군 뷰, 상단 '1/5' 가시).

## 스텝 4 — 가시성 게이팅 (④ 엑스트라/종료 숨김)
```
[진행: Maintenance]          counterRoot.active=True  '1/5'   (노출)
[종료: BattleWin]            counterRoot.active=False         (숨김)
[복귀: Maintenance]          counterRoot.active=True  '1/5'   (재노출)
[종료: BattleLose]           counterRoot.active=False         (숨김)
[엑스트라 활성+Maintenance]  counterRoot.active=False         (엑스트라 숨김)
[엑스트라 복원(false)+Maint] counterRoot.active=True  '1/5'   (재노출)
origExtra restored=True
```
판정: 전장 최종 승/패(BattleWin/BattleLose)·엑스트라 활성 구간 숨김, 진행 페이즈 노출 — 설계 OQ-2/OQ-3 게이팅 정확. IsExtraRoundActive 원복. ✅

## 스텝 5 — 현재값 갱신 (④)
```
orig RoundIndex=1
set RoundIndex=2 -> [refresh] counterText='2/5'   (현재값 갱신)
restored RoundIndex=1 -> [refresh] counterText='1/5'
```
판정: RefreshCounter가 페이즈 진입마다 RoundManager.RoundIndex를 재독해 분수 재조립(1/5→2/5→1/5). 라운드 진행 시 현재값 갱신 확인(전투 라운드 실전환 없이 RoundIndex 구동으로 결정적 검증; Formatter 자체는 EditMode 9/9). RoundIndex 원복. ✅

## 스텝 6 — 회귀
```
콘솔 error = 0 (게임 코드 에러 없음, MCP 연결 로그만). RefreshCounter의 battlefield-null LogError 오탐 없음(Battlefield.Rounds 정상).
```
판정: 회귀 없음. ✅

## 스텝 7 — 정리
```
RoundIndex=1·IsExtraRoundActive=false 복원, isPaused=false, timeScale=1 → manage_editor{stop}
editor_state: is_playing=false, is_paused=false, idle, external_changes_dirty=false
final live: phase=Maintenance RoundIndex=1 counterRoot.active=True '1/5'
```

## 참고 (라벨·범위)
- 카운터가 "라운드" 정적 라벨 없이 순수 분수 "1/5"로 렌더 — 설계 OQ-1상 "라운드" 라벨 형태(텍스트/아이콘)는 **디자인 몫**(코드는 분수만 조립). DoD-S1("현재/전체, 예 5/6")는 분수 표기로 충족. 라벨 유무는 기능 문제 아님.
- 엑스트라 구간 라이브 진행 지표는 Task-13 범위 밖(설계 경계). 본 작업은 엑스트라 시 정규 카운터 '숨김'만 담당 — 확인됨.
