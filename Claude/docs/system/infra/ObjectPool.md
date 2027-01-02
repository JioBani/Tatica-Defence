# 전장 오브젝트 풀

[ObjectPooler](../../../../Assets/Game/Shared/Infrastructure/ObjectPooler.cs)는 한 씬에서 프리팹별로 객체를 보관한다. 키는 프리팹 에셋의 참조다. 같은 이름의 프리팹도 참조가 다르면 별도로 보관한다. [Poolable](../../../../Assets/Game/Shared/Infrastructure/Poolable.cs)은 자신을 만든 풀과 보관 위치를 기억한다.

## 생성과 재사용

1. `Spawn` 또는 `SpawnUI`를 호출하면 해당 프리팹의 비활성 객체를 찾는다.
2. 새로 만들 때는 꺼진 부모 아래에서 생성한다. `Awake`가 실행되기 전에 풀과 보관 위치를 지정하고, [PooledObjectConnection](../../../../Assets/Game/Battle/Bootstrap/PooledObjectConnection.cs)이 전장 의존성을 연결한다. 연결에 실패한 객체는 폐기한다.
3. 꺼낼 때 사용처가 지정한 부모와 위치를 반영한 뒤 활성화한다. 일반 객체는 월드 좌표, UI는 `anchoredPosition`을 사용한다.
4. `Poolable.DeSpawn()`이 원래 풀에 반환한다. 다른 풀로의 반환은 거절한다. 원래 풀은 객체를 끄고 보관 위치로 옮긴다.

## 한 번 연결할 것과 매번 초기화할 것

씬에 속한 스케줄러, 전투 계산기와 사건 전달 경로는 최초 생성 때 연결한다. 배치, 대상, 능력치, 진행 중인 효과와 공격 반복은 스폰마다 수명이 달라진다. 반환된 객체와 새로 나온 객체가 같은 Unity 인스턴스일 수 있으므로 지연된 [투사체](투사체.md)는 생성 건과 전투 시도를 함께 확인한다.

[씬 수명](씬수명과접근.md) · [반복 작업과 취소](비동기와타이밍.md) · [상태효과](StatusEffect.md)
