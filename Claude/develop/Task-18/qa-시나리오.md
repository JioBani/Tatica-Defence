# QA 시나리오 — Task-18 소환술사 능력치 편입

> 재실행 가능한 라이브 검증 절차. Play 진입(전장) 상태에서 소환술사 4기가 존재함을 전제.
> DoD: S1(공통 시트·데미지 경로 동일) / S2(공통 능력치 전부 보유 + 체력변화→체력바 갱신) / S3(선택 시 패널로 주요 능력치 표시).

## 전제 / 정리
- `manage_editor{action:play}` 로 Play 진입 → 검증 → **종료 시 `manage_editor{action:stop}`** (지시서 §6 정리).
- `GetSummonerState` 로 소환술사 instanceId 확보(예: 레인0 #-47292).
- execute_code 조작은 원본 저장 → try/finally 복구(체력·패널).

## S1/S2 — 공통 시트·경로 + 전부 보유 (관측)
`execute_code`: 대상 소환술사의 `Unit.StatSheet` 를 읽어
1. `StatSheet.GetType()` 이 소환수(비-소환술사 Unit)의 것과 **동일 `UnitStatSheet`** 인지,
2. `StatSheet.Enumerate()` 가 **10종** 이고 각 CurrentValue 가 초기화(무력화 0 없음)·Health=MaxHealth 인지,
3. 공통 `Attacker` 컴포넌트 보유(→DamageCalculator 공통 경로)인지 판정.

## S2 ② — 체력 변화 → 체력바 갱신 (행동→관측→판정, try/finally 복구)
`execute_code`: `healthBar`(protected)→`insideSprite`/`outlineSprite`(private) 반사 취득 →
`StatSheet.SetCurrentHealth(MaxHealth*0.5)` / `0` 로 체력 변경 후 `insideSprite.size.x / outlineSprite.size.x` 가 rate(0.5/0.0)로 갱신되는지 확인 → 원복. 갱신되면 `Health.OnChange→healthBar.Display` 구독(=`base.Awake()` 배선)이 살아있음.

## S3 ③ — 선택 → 패널 주요 능력치 (행동→관측→판정, Hide 복구)
`execute_code`:
1. 소환술사의 `Selectable2D`+`Collider2D` 존재·활성 + Selectable 의 GO가 `Unit` 보유(실제 클릭 도달성) 확인.
2. **실제 클릭과 동일하게** `GlobalEventBus.Publish(new OnObjectSelectedEvent(selectable.gameObject, pos))` 발행.
3. `StatInfoPanel` 의 `gameObject.activeSelf==true`, `_currentUnit==대상`, `_spawnedCells.Count==10`(MainStats 6+SubStats 4) 판정 → `Screenshot` → `panel.Hide()`.

## 판정 매핑
| DoD | 방법 | 결과(2026-07-12) |
|-----|------|------|
| S1 | StatSheet 동일 클래스 + Attacker 보유 | PASS |
| S2(보유) | Enumerate 10종 초기화 | PASS |
| S2(체력바) | SetCurrentHealth → insideSprite 갱신 | PASS |
| S3 | 선택 이벤트 → 패널 10셀 | PASS |

## 관측면 한계(개선 여지)
- `GetUnitStats`(스탯 드릴다운) 미구현 → 10종 스탯 확인은 execute_code 반사로 대체. B-1/B-2(개선점) 들어오면 엔드포인트만으로 가능.
- 소환술사 실제 공격 실행(데미지 경로 발현)은 조직적 트리거가 드묾 → 구조·배선 확인으로 대체(상세설계 §런타임 확정 #3 동일 범위).
