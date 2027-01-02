# QA 실행 로그 — Task-18 소환술사 능력치 편입

실행: 2026-07-12 / 대상: DoD-S1(공통 능력치 시트·데미지 경로 소환수와 동일) · DoD-S2(공통 능력치 전부 보유) · DoD-S3(선택 시 패널로 주요 능력치 표시)
결정: 공통 능력치 = 10종(주요 6 + 부가 4), 패널 표시집합 = 그 10종(별도 숨김 없음).

## 환경
- `manage_editor{action:play}` 로 Play 진입(Task-5 때 게이트웨이/버전 환경 해결됨). 종료 시 `manage_editor{action:stop}` 로 Play 종료.
- `GetSummonerState`: 소환술사 4기(레인 0~3, `미야모토 무사시`/`아르토리아`/`타마모 캣`/`이슈타르`, health 10/10, Waiting) 확인. 대상: #-47292(미야모토 무사시, 레인0).
- 코드 확정: `Summoner.Awake()` 가 `protected override` + `base.Awake()` 로 정정됨(은닉 해소) — Summoner.cs 확인.

## DoD-S1/S2 — 공통 능력치 시트·경로 + 전부 보유 (execute_code 실측)
```
summoner=Summoner(Clone) #-47292
StatSheet type=...UnitStatSheets.UnitStatSheet
non-summoner Unit StatSheet type=...UnitStatSheets.UnitStatSheet   ← 소환수와 동일 클래스
Health=10.00 MaxHealth=10.00
-- 10 common stats (CurrentValue) --
  MaxHealth=10.000  Attack=100.000  Defense=0.000  AttackSpeed=1.000  AttackRange=5.000
  MoveSpeed=1.000  CriticalChance=0.000  CriticalDamageMultiplier=1.500  CooldownReduction=0.000  DamageDealtIncrease=0.000
statCount=10
Attacker present=True
```
- 판정: 소환술사가 **소환수와 동일한 `UnitStatSheet` 클래스**를 사용(동일 타입 확인) + **공통 능력치 10종 전부 초기화**(statCount=10, 무력화 0 없음 — 0값은 additive/기본값 정상) + Health=MaxHealth(스탯 원천 초기화 정상) + **공통 `Attacker`(→DamageCalculator, 유닛 타입 독립) 보유**.
- **DoD-S1(공통 시트·데미지 경로 동일)**: PASS(구조·런타임). **DoD-S2(10종 전부 보유)**: PASS.
- 보완 노트: 소환술사가 전투 중 실제 공격을 조직적으로 실행하는 장면(레인 끝 고정·Waiting 특성상 드묾)은 이번에 트리거하지 않음 — 데미지 경로는 공통 Attacker+공통 StatSheet 로 **구조·배선 확인**(상세설계 §런타임 확정 #3와 동일 범위). 미실행일 뿐 결함 아님.

## DoD-S2 ② — 체력 변화 시 체력바 갱신 (Awake 은닉 해소 핵심) (execute_code 실측)
```
BEFORE   Health=10.00 insideX=5.000 outlineX=5.000 fillRate=1.000
AFTER 50% Health=5.00  insideX=2.500 outlineX=5.000 fillRate=0.500
AFTER 0%  Health=0.00  insideX=0.000 outlineX=5.000 fillRate=0.000
RESTORED Health=10.00 insideX=5.000 outlineX=5.000 fillRate=1.000
```
- `StatSheet.SetCurrentHealth` 로 체력 변경 → `Health.OnChange` 구독(=`base.Awake()` 배선)이 `healthBar.Display(rate)` 를 호출해 `insideSprite.size.x` 가 rate에 맞춰 갱신됨(1.0→0.5→0.0). 은닉 해소 전이라면 구독이 없어 갱신 안 됨.
- **DoD-S2(체력변화→체력바 갱신)**: PASS. (검증 후 체력 원복)

## DoD-S3 ③ — 선택 시 패널 열림 + 주요 능력치 표시 (execute_code + 스크린샷)
```
Selectable2D present=True enabled=True onGOwithUnit=True   ← 실제 클릭 도달 가능(Unit GO에 부착)
Collider2D present=True enabled=True                        ← 레이캐스트 타겟
panel activeBefore=False → activeAfter=True, currentUnitIsThisSummoner=True
spawnedCells=10 (MainStats=6 + SubStats=4 = 10)
MainStats=MaxHealth,Attack,Defense,AttackSpeed,CooldownReduction,AttackRange
SubStats=MoveSpeed,CriticalChance,CriticalDamageMultiplier,DamageDealtIncrease
```
- 실제 클릭과 동일하게 **소환술사의 `Selectable2D` GameObject**로 `OnObjectSelectedEvent` 발행 → `StatInfoPanel` 이 열리고 이 소환술사에 바인딩, **주요 10종(주요 6+부가 4) 셀 표시**. 14종 아님·숨김 없음(결정 정합).
- 소환술사가 실제 레이캐스트 대상(Selectable2D+Collider 활성, Unit GO 부착)임을 확인 → 상세설계 §런타임 확정 #1(클릭 선택 가능 여부) 충족.
- 스크린샷: `QA_Screenshots/qa_20260712_043003_185.png`(전장·소환술사 렌더 확인. 패널 열림·10셀은 상기 실측이 authoritative).
- **DoD-S3(선택→패널 주요능력치 표시)**: PASS. (검증 후 패널 Hide)

## 결론
- DoD-S1 / DoD-S2 / DoD-S3 — **전부 통과**. 지적 0건.
- 정리: 체력 원복 + 패널 Hide + Play 종료 완료.
