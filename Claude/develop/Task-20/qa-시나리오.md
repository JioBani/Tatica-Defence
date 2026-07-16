# Task-20 — QA 시나리오 (전투 중 남은 침략자 수 표시 UI)

> 대상: DoD-S4(관측 표면 RxValue) / S5(우상단 '남은 침략자 수: n' 표시·갱신) / S6(전투 페이즈 생명주기) + 스폰 상한 탐지 가드 오탐 없음 + 회귀. 매체: `execute_code`(RxValue·HUD 리플렉션 관측 + 실 이벤트 주입) + QA 게이트웨이(GetBattleState/StartCombat/Step/RunUntil/Resume/Screenshot) + `manage_editor`(Play).
>
> **엔드포인트 보완 사유(조용한 스킵 아님)**: GetCombatState.remaining은 존재하나 HUD 텍스트·displayRoot 토글·RxValue 내부 상태는 QA 커맨드에 없음 → `execute_code` 리플렉션으로 보완 관측.
>
> **운영 특이(중요)**: 라운드1 전투(침략자 2)가 MCP 왕복 지연보다 빠르게 종결돼 폴링으로는 전투 중간 상태를 못 잡음. 또 진입 시 `EditorApplication.isPaused=True` 잔류가 관찰됨(시뮬 정지). → **QA `Step`으로 전투를 프레임 단위로 홀드**하고, 홀드 중 **실 처치 이벤트(`AggressorDefeatedEventDto`, Aggressor.OnDown이 발행하는 바로 그 이벤트)를 GlobalEventBus로 주입**해 카운트다운 감소를 결정적으로 검증. RunUntil은 전투 종결 엣지가 arming 전에 지나가 timeout(재무장 안전 특성) — 상태는 직접 관측으로 대체.

## 전제
- 씬 Battle.unity, 라운드1. 스폰엔트리 1개(count=2) → 웨이브 총량=2(프리뷰 '총 2마리'와 동일 출처 `NextWaveCompositionAssembler.TotalCount`). 상한 `MaxSpawnCountPerEntry=4`.

## 스텝 (행동 → 관측 → 판정)
1. `manage_editor{play}` → isPaused 잔류 해제(`isPaused=false`) → `GetBattleState`(Maintenance).
2. **베이스라인(정비)** execute_code: UI 배선(aggressorManager/displayRoot/remainingCountText), `displayRoot.activeSelf`(S6 미노출=false), `RemainingWaveAggressorCount.Value`(=0), 스폰엔트리 raw 합(=2) vs 실효 합 min(count,4)(=2) → **가드 예측(raw==eff → LogError 없음)**, `RoundInfoViewer.totalCountText`(='총 2마리') 교차확인.
3. **전투 진입** `StartCombat` → `Step{frames:3}`로 Ready→Combat 홀드 → execute_code: phase=Combat, `displayRoot.active`(S6 노출=true), `RxValue`(=2), `text`(='남은 침략자 수: 2'), 콘솔 error(가드 오탐 없음). `Screenshot`로 우상단 '남은 침략자 수: 2' 채증.
4. **감소→0(S4/S5)** 홀드 중 `AggressorDefeatedEventDto` 2회 주입: RxValue 2→1→0, text '…2'→'…1'→'…0', `_defeated` 0→1→2 관측. (listCount=0=미스폰 상태에서 감소 → **스폰 시차 무관 단조 감소** 동시 입증.) `Screenshot`로 '남은 침략자 수: 0' 채증.
5. **생명주기 이탈(S6)** `Resume` → 전투 종결 후 관측: `displayRoot.active`(=false, 미노출), `RxValue`/`_waveTotal`/`_defeated`(=0, 리셋).
6. **회귀/가드** 콘솔 error 0, `RoundAggressorManager` 필터 로그 0(가드 오탐 없음).
7. **정리** isPaused=false·timeScale=1 복원 → `manage_editor{stop}` → editor_state is_playing=false/is_paused=false 확인.

## 재현 요지 (execute_code, CodeDom/C#6)
- 리플렉션 getter `Get(obj,name)`(property→field). RxValue 값=`Get(rx,"Value")`.
- 실 이벤트 주입: `Common.Scripts.GlobalEventBus.GlobalEventBus.Publish(new Scenes.Battle.Feature.Events.AggressorDefeatedEventDto())`.
- 전투 홀드: qa_await `Step{frames:N}`(정지 보장 후 N프레임 전진, 종료 시 정지 유지).

(관측 스냅샷 원문은 qa-실행로그.md.)
