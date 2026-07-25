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
