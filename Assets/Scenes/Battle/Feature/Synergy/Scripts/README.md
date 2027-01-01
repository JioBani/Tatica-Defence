# 시너지 구현 안내

활성 단계와 배치 반영 순서는 [시너지](../../../../../Claude/docs/system/시너지.md)에서 확인한다. 전투 중 적중과 상태 전환은 [상태효과와 전투 반응](../../../../../Claude/docs/system/infra/StatusEffect.md)의 대기열을 사용한다.

소속 유닛과 비소속 유닛의 효과 모두 `SynergyStatusEffect`를 사용한다. 단계와 대상 변경에 따른 제거는 `SynergyController`가 관리한다. 새 동작의 키와 구현은 `BattleSynergies.Registrations`에 연결한다.
