# Task-13 — QA 시나리오 (라운드 카운터 현재/전체 표시·상시 노출 정정)

> 대상: DoD-S1(현재/전체 분수 "5/6" 표시) / S2(전체=전장 정의 정규 라운드 수) / S3(적 진영 뷰 전환과 무관하게 상시 노출 — 뷰 종속 해제, test 미커버 핵심) + 가시성 게이팅(엑스트라/전장 종료 숨김·진행 갱신) + 회귀. 매체: `execute_code`(카운터 UI·SwitchView·페이즈 게이팅 리플렉션 관측/구동) + Screenshot + `manage_editor`(Play). **정비 페이즈 단독 검증**(전투 불필요).
>
> **엔드포인트 보완 사유**: 라운드 카운터 표시·뷰 종속·가시성 게이팅은 QA 커맨드에 없음 → execute_code 리플렉션 보완(관측 + 실 SwitchView()/페이즈 리스너 구동).

## 전제
- 씬 Battle.unity, 라운드1 정비. Battlefield.Rounds.Count(정규 라운드 수)=5. 카운터 컴포넌트 `RoundCounterUiManager`(counterRoot/counterText), 순수조립 `RoundCounterFormatter.Build(current,total)="{c}/{t}"`. 뷰 전환 `SwitchViewManager.SwitchView()`(roundPanel=적진영프리뷰 토글).

## 스텝 (행동 → 관측 → 판정)
1. `manage_editor{play}` → isPaused 해제 → Maintenance.
2. **베이스라인(S1·S2·DD-3)** execute_code: RoundIndex, Battlefield.Rounds.Count, IsExtraRoundActive. counterRoot.activeSelf(진행 중 노출)·counterText(='{RoundIndex}/{count}'). counterRoot가 roundPanel 하위 아님(구조 독립). SwitchViewManager.roundText 필드 제거 확인.
3. **뷰 종속 해제(S3, 핵심)** execute_code: `SwitchView()`를 3회 토글하며 매 단계 counterRoot.activeSelf + roundPanel.activeSelf + isEnemyView 기록 → counterRoot 상시 true(뷰 무관), roundPanel만 토글. Screenshot(적진영·아군진영 뷰 각각 카운터 '1/5' 가시).
4. **가시성 게이팅(④)** execute_code: `IStateListener<PhaseType>.OnStateEnter`를 직접 구동 — Maintenance(노출) / BattleWin(숨김) / Maintenance(복귀 노출) / BattleLose(숨김) / IsExtraRoundActive=true+Maintenance(엑스트라 숨김) / 복원(노출). (실 게임 페이즈 미전이 — 카운터 리스너만 구동, 상태 복원.)
5. **현재값 갱신(④)** execute_code: RoundIndex를 2로 설정 후 refresh → counterText='2/5' 확인 → RoundIndex=1 복원 → '1/5'. (Formatter 단위테스트 + RefreshCounter 라이브 재독 결합.)
6. **회귀** 콘솔 error 0(게이팅 경로의 battlefield-null LogError 오탐 없음 포함).
7. **정리** RoundIndex·IsExtraRoundActive 복원·isPaused=false·timeScale=1 → `manage_editor{stop}` → editor_state is_playing=false/is_paused=false.

## 재현 요지 (execute_code, CodeDom/C#6)
- 뷰 토글: `((SwitchViewManager)sv).SwitchView()`.
- 페이즈 게이팅: `((IStateListener<PhaseType>)rc).OnStateEnter(PhaseType.BattleWin 등)`.
- 현재값: RoundManager RoundIndex 리플렉션 set→refresh→restore.

(관측 스냅샷 원문은 qa-실행로그.md.)
