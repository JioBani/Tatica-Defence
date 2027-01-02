# Task-15 — QA 실행 로그 (관측 스냅샷 원문)

- 실행 일시: 2026-07-25 · Unity `Tatica Defence@70cf0f5e`(6000.4.5f1), 씬 Battle.unity
- Play: `manage_editor{play}` → 검증 → `{stop}`(종료 시 is_playing=false, is_paused=false 확인). 씬 git-revert 미사용.
- 브리지 주의: MCP 연결이 세션 중 불안정(콘솔에 handler 로그) — 타임아웃 시 연타 재시도 없이 1회씩 진행.

---

## 스텝 1 — 베이스라인
```
phase=Maintenance  SynergyManager=True
GetSynergyState: 전 시너지 count=0, nextThreshold=2 (활성 없음)
```

## 스텝 2 — 시너지 활성 (정비, 실 배치 경로)
```
GenerateDefender(appearUnits[0]=ID101 중갑전사)=True, (appearUnits[1]=ID102 창술사)=True
GetBenchState: instanceId -68424(중갑전사, synergies[데마시아,맹독]) / -68506(창술사, synergies[데마시아,불굴])
PlaceUnit(-68424,{lane0,col0})=placed:true    PlaceUnit(-68506,{lane1,col0})=placed:true
GetSynergyState: 프렐요드 count=2 activeThreshold=2 nextThreshold=4   ← 임계 도달·활성
                 (맹독 count=1, 불굴 count=1 = 미활성 정상)
```
판정: 정비에서 시너지 활성화 성립(유니크 2기 → 티어 활성). 배치는 실제 드래그 경로(PlaceUnit)로 수행. ✅

## 스텝 3 — PRE-COMBAT 지문 (정비)
```
=== PRE-COMBAT FINGERPRINT === phase=Maintenance
[ctrl] 프렐요드 tier=ACTIVE Count=2 synergyDefenders=2 appliedSSE=2
   SSE[FreljordSynergyStatusEffect] hash=244041800    on 중갑전사 expired=False
   SSE[FreljordSynergyStatusEffect] hash=-1305065868  on 창술사   expired=False
def#0 중갑전사 BattleArea state=Idle activeEffects=[FreljordSynergyStatusEffect]
def#1 창술사   BattleArea state=Idle activeEffects=[FreljordSynergyStatusEffect]
(스탯 수정자: 프렐요드는 on-hit 서리둔화형 SSE로 보유자 스탯 수정자 0이 정상 — 지속 지표는 SSE 인스턴스·티어)
```

## 스텝 4 — 페이즈 경계 통과 (전투 진입 직후, Step 홀드)
```
StartCombat => started:true ;  Step{frames:3} => paused:true
=== IN-COMBAT === phase=Combat (timeScale=0 홀드)
[ctrl] 프렐요드 tier=ACTIVE Count=2 synergyDefenders=2 appliedSSE=2
   SSE hash=244041800    on 중갑전사 expired=False
   SSE hash=-1305065868  on 창술사   expired=False
def#0/def#1 activeEffects=[FreljordSynergyStatusEffect] (BattleArea)
```
판정: **경계에서 SSE 인스턴스 hash 완전 동일** → 소실 후 재적용(깜빡임) 없이 동일 효과가 그대로 이어짐. 티어·Count 불변. ✅ (A-1 진입부, A-2, 요지 ②)

## 스텝 5 — 전투 구간~종료 후
```
Resume => timeScale=1 ;  RunUntil{aggressorDied} => timeout(전투가 침략자 사망 엣지 없이 진행/종결; 재무장 없이 1회)
=== MID/POST COMBAT SAMPLE === phase=Maintenance (전투 종결·다음 정비 진입) timeScale=1 isPaused=False
aggressors: activeCount=0 state=Waiting waveRemaining=0   ← 전투 사이클 종료 확인
[ctrl] 프렐요드 tier=ACTIVE Count=2 appliedSSE=2
   SSE hash=244041800    on 중갑전사 expired=False
   SSE hash=-1305065868  on 창술사   expired=False
def#0 중갑전사 state=Waiting activeEffects=[FreljordSynergyStatusEffect]
def#1 창술사   state=Waiting activeEffects=[FreljordSynergyStatusEffect]
```
판정: 정비 → 전투 진입 → 전투 진행 → 전투 종료 → 다음 정비까지 **동일 SSE 인스턴스·ACTIVE 티어 유지**. 전투 전 구간에서 효과가 끊기지 않음. ✅ (A-1 종료부, A-2)
- A-3(다운 시 드롭 없음): 본 회차에서 디펜더 다운은 발생하지 않았으나(state=Waiting/Idle, 전투 종결까지 생존), 구조상 드롭 경로는 despawn(판매) 트리거뿐이며 다운은 `_synergyDefenders` 제거를 유발하지 않음(코드 자명 + 전투 종료 후에도 appliedSSE=2 유지로 간접 확인). 다운 강제 유발은 미수행 — §미검증 참조.

## 스텝 6 — 가드 오탐(B-2) · 회귀
```
read_console(types=[error,warning], filter="Synergy") => 0 entries
   → 정상 흐름(생성·배치·활성·전투 진입·전투·종료) 전 구간에서 가드 LogError/LogWarning 오탐 0
read_console(types=[error]) => MCP 브리지 로그 4건만(Client handler exited / disposed object) — 게임 코드 에러 0
```
판정: fail-loud 가드가 정상 플레이에서 조용함(B-2) ✅ / 회귀 없음 ✅

## 스텝 7 — 정리
```
isPaused=false, timeScale=1 복원 → manage_editor{stop}
editor_state: is_playing=false, is_paused=false, idle, external_changes_dirty=false
```

## 미검증 (조용한 스킵 아님 — 명시)
- **B-1 가드 양성 발화**: 전투 중 재계산을 인위 유발(전투 중 배치변경/판매 이벤트 강제 발행)해야 LogError 관측 가능 — 정상 게임에서 도달 불가한 상태를 강제로 만드는 것. dispatch 요지 ③은 "정상 플레이 오탐 없음"이라 그 축을 검증했고, 판정 로직은 순수 함수로 test EditMode 7/7 커버. impl이 원하면 이벤트 강제 발행으로 추가 확인 가능.
- **A-3 다운 강제**: 본 회차 디펜더 다운 미발생. 코드상 다운은 시너지 재계산 트리거가 아니며(despawn만 트리거), 전투 종료 후 appliedSSE=2 유지로 간접 확인. 강제 다운 후 재확인이 필요하면 요청 시 수행.
- **전술 지원 효과**: 작업 경계상 범위 밖(미구현 시스템) — 검증 대상 아님.

---

# 추가 검증 (impl 요청분 — B-1 가드 양성 발화 · A-3 다운 시 유지)

2차 Play 재점유. 정비에서 유니크 2기(ID101·ID102) 생성 → PlaceUnit 실배치 → 프렐요드 활성 → StartCombat → `Step{3}` 전투 홀드. (이 회차 SSE hash: -1780513178 중갑전사 / 965346450 창술사)

## B-1 — 가드 양성 발화 (배선 감지→로그가 실제로 이어졌는가)
행동: 전투 홀드 중 **실제 이벤트 타입**으로 재계산 트리거 강제 발행
`GlobalEventBus.Publish(new OnDefenderPlacementChangedEventDto(창술사, Placement.WaitingArea))`
```
[BEFORE] 프렐요드 tier=ACTIVE Count=2 synergyDefenders=2 appliedSSE=2
           SSE hash=-1780513178 on 중갑전사 / 965346450 on 창술사
[ACT]    전투 중(phase=Combat) 배치변경 이벤트 강제 발행
[AFTER]  프렐요드 tier=NONE Count=1 synergyDefenders=1 appliedSSE=0
```
콘솔(read_console types=[error] filter="SynergyController"):
```
[SynergyController] 전투 페이즈 중 시너지 재계산이 발생했습니다 — 전투 중 시너지 지속 불변식 위반입니다.
  전투 도중 시너지 효과가 끊길 수 있습니다. (시너지: 프렐요드(Freljord), 트리거: Defender 배치 변경)
[SynergyController] 전투 페이즈 중 시너지 재계산이 발생했습니다 — ... (시너지: 신속(TestSwift), 트리거: Defender 배치 변경)
```
판정 **B-1 ✅**: 전투 중 재계산 시 개발용 LogError가 **실제로 발화**하며, 진단 정보(시너지명·Id·트리거명)까지 포함. 감지→로그 배선이 살아 있음(회귀 시 조용히 넘어가지 않음). 영향받은 두 시너지 각각 1회 발화.
판정 **B-3 ✅**: 같은 발행에서 **기존 재계산 동작이 그대로 수행**됨(Count 2→1, synergyDefenders 2→1, 티어 해제, appliedSSE 2→0). 가드는 알리기만 하고 동작을 바꾸지 않음.

## A-3 — 전투 중 다운 시 시너지 유지 (직접 관측)
준비: 배치 복원 발행으로 시너지 재활성(이 발행도 전투 중이라 가드 발화가 정상 — 의도된 인위 조작)
```
[RESTORED]   프렐요드 tier=ACTIVE Count=2 synergyDefenders=2 appliedSSE=2
               SSE hash=1493093082 on 중갑전사 / -56014586 on 창술사
[ACT]        전투 중 중갑전사 강제 Downed 전이 (ActionStateController.RequestStateChange(Downed))
             중갑전사 state=Downed activeInHierarchy=True
[AFTER DOWN] 프렐요드 tier=ACTIVE Count=2 synergyDefenders=2 appliedSSE=2
               SSE hash=1493093082 on 중갑전사 / -56014586 on 창술사   ← 다운 전과 완전 동일
```
추가 관측: 강제 다운으로는 **가드 로그가 추가 발화하지 않음**(콘솔 SynergyController 항목 수 불변) → 다운이 재계산 트리거가 아님을 실측 확인.
판정 **A-3 ✅**: 전투 중 소환수가 다운(체력 0/Downed)돼도 티어 ACTIVE·appliedSSE·SSE 인스턴스 hash가 모두 동일하게 유지 — 시너지 효과 드롭 없음.

## 정리 (추가 검증분)
```
isPaused=false, timeScale=1 → manage_editor{stop}
editor_state: is_playing=false, is_paused=false, idle
인위 조작(이벤트 강제 발행·강제 다운)은 런타임 상태 한정 → Play 종료로 전량 폐기. 씬·에셋·코드 미변경(git-revert 미사용).
```

## 추가 검증 판정 종합
- B-1 ✅ 가드 양성 발화(배선 확인) / B-2 ✅ 정상 흐름 오탐 0(1차) / B-3 ✅ 동작 미변경
- A-1 ✅ A-2 ✅ (1차) / A-3 ✅ 다운 시 유지(직접 관측)
- **검증관점 A·B 전 항목 충족. 신규 지적 0건.**
