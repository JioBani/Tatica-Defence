# 시너지 구현 안내

활성 단계와 배치 반영 순서는 [시너지](../../../../../Claude/docs/system/시너지.md)에서 확인한다. 전투 중 적중과 상태 전환은 [상태효과와 전투 반응](../../../../../Claude/docs/system/infra/StatusEffect.md)의 대기열을 사용한다.

이 폴더에는 시너지와 씬의 유닛을 잇는 공용 코드만 둔다. 시너지별 효과는 소환술사 시너지면 `Assets/Game/Summoners/<소환술사>/Synergy`, 공용 항목이면 `Assets/Game/Synergies/<항목>`에 둔다.

- `SynergyController`가 단계와 대상에 맞춰 효과를 걸고 걷는다.
- `SynergyStatusEffect`가 효과 하나를 활성 단계에 연결한다.
- 시너지별 구현은 `ISynergyBehavior`와 `ISynergyEffect`이며, 유닛과 씬은 `ISynergyEffectHost`로만 다룬다.
- 새 동작의 키와 구현은 `Assets/Game/Battle/Bootstrap/BattleSynergies.cs`에 등록한다.
