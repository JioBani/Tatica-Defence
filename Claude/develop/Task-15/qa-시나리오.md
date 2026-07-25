# Task-15 — QA 시나리오 (전투 페이즈 중 시너지 효과 지속 보장)

> 대상: 검증관점 A-1(전투 진입~종료 동안 시너지 효과 유지)·A-2(전투 중 활성 티어 불변)·A-3(다운 시 드롭 없음) + B-2(정상 흐름 가드 오탐 없음) + 페이즈 경계 소실/재적용 깜빡임 없음 + 회귀. B-1(가드 인위 발화)은 아래 §미검증 참조. 매체: QA 게이트웨이(GetSynergyState/GetBenchState/PlaceUnit/StartCombat/Step/Resume/RunUntil) + `execute_code`(SSE 인스턴스 identity·ActiveTier 리플렉션 관측) + `manage_editor`(Play).
>
> **엔드포인트 보완 사유**: GetSynergyState는 count/threshold만 노출 — **SSE 인스턴스 동일성**(소실·재적용 구분)과 `_appliedDefenders`/ActiveTier 내부 상태는 커맨드에 없음 → execute_code 리플렉션으로 보완. 지속 검증의 핵심은 "같은 SSE 인스턴스가 유지되는가"라 identity(GetHashCode) 대조가 결정적.

## 핵심 관측 지표 (왜 이것인가)
시너지 효과(SSE)는 `ActiveTier` 구독 종속이라 **티어가 유지되는 한 유지**되고, 티어를 바꾸는 것은 재계산 트리거(배치 변경·판매) 둘뿐이다. 따라서 지속 = ① ActiveTier ACTIVE 유지 ② `_appliedDefenders`의 **SSE 인스턴스 hash 동일**(hash가 바뀌면 제거→재부여=깜빡임) ③ defender의 activeEffects에 SSE 잔존.

## 스텝 (행동 → 관측 → 판정)
1. `manage_editor{play}` → isPaused 해제 → Maintenance 확인. `GetSynergyState`(전 시너지 count=0 베이스라인).
2. **시너지 활성(정비)**: `DefenderManager.GenerateDefender`로 유니크 2기 생성(ID101 중갑전사·ID102 창술사) → `GetBenchState`로 instanceId 확보 → `PlaceUnit`(실 드래그 경로)로 각각 그리드 배치 → `GetSynergyState`로 임계 도달 확인(프렐요드 count=2, activeThreshold=2).
3. **PRE-COMBAT 지문**: execute_code — 컨트롤러별 ActiveTier/Count/`_synergyDefenders`/`_appliedDefenders`와 **SSE 타입·hash·IsExpired**, defender별 activeEffects 기록.
4. **페이즈 경계 통과**: `StartCombat` → `Step{frames:3}`(전투 진입 직후 홀드) → 동일 지문 재측정 → PRE와 **hash 대조**(동일=소실·재적용 없음, tier ACTIVE 유지).
5. **전투 구간~종료**: `Resume` → (`RunUntil{aggressorDied}` 시도) → 전투 종결 후 지문 재측정 → 전투 전 구간·종료 시점까지 tier/SSE 동일 확인.
6. **가드 오탐(B-2)·회귀**: `read_console` filter=Synergy 로 정상 흐름 중 LogError/LogWarning 0 확인 + 전체 error 0 확인.
7. **정리**: isPaused=false·timeScale=1 → `manage_editor{stop}` → editor_state is_playing=false/is_paused=false.

## 재현 요지 (execute_code, CodeDom/C#6)
- 제네릭 베이스 필드 접근은 타입 계층을 거슬러 탐색하는 `GetDeep(obj,name)` 필요(`_appliedDefenders`·`Activation`은 base에 있음 — 단순 GetType().GetField는 -1/null 반환).
- 지문: `_controllers` 순회 → `Activation.ActiveTier.Value` / `Activation.Count` / `_appliedDefenders`(Defender→SSE) → `sse.GetHashCode()`.

## 미검증 (조용한 스킵 아님 — 명시)
- **B-1(가드 인위 발화)**: 전투 중 재계산을 인위로 유발(전투 중 배치변경/판매 이벤트 강제 발행)해야 LogError를 볼 수 있다. 이는 **정상 게임에서 불가능한 상태를 QA가 억지로 만드는 것**이고, 본 dispatch 요지 ③은 "정상 플레이에서 오탐 없이 조용한지"이므로 그 축(B-2)을 검증했다. 가드 판정 로직 자체는 순수 함수(`IsRecalculationForbidden(Combat)==true`)로 test 멤버 EditMode 7/7이 커버. 필요 시 QA에서 이벤트 강제 발행으로 추가 확인 가능(impl 요청 시 수행).

(관측 스냅샷 원문은 qa-실행로그.md.)
