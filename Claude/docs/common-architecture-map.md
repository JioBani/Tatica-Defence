# 공통 기반 아키텍처 맵

새 파일의 위치는 [폴더 구조](refactoring/architecture.md#폴더-구조)에서 정한다. 공용 코드가 특정 게임 행동이나 시너지 종류를 알아야 한다면 그 기능에서 소유한다.

## 공용 도구

| 필요한 일 | 담당 | 구현 |
|---|---|---|
| 상태 알림과 구독 | [상태 전이 연결](system/infra/StateBase.md), [값 관찰](system/infra/Rx.md) | [Shared](../../Assets/Game/Shared)의 IStateSource, IStateListener, RxValue, IReadOnlyRxValue |
| 반복과 지연 | [시간과 취소](system/infra/비동기와타이밍.md) | [Timer](../../Assets/Game/Shared/Timer.cs), [TimerScheduler](../../Assets/Game/Shared/Infrastructure/TimerScheduler.cs) |
| 목록을 순회하는 동안 추가·삭제 | SafeIterationList | [Shared](../../Assets/Game/Shared/SafeIterationList.cs) |
| 풀과 객체 수명 | [풀 대여·반환](system/infra/ObjectPool.md) | [ObjectPooler와 Poolable](../../Assets/Game/Shared/Infrastructure) |
| 드래그 | [입력 이벤트](system/infra/Draggable.md) | [Draggable2D](../../Assets/Game/Shared/Infrastructure/Draggable2D.cs)와 [DropZone2D](../../Assets/Game/Shared/Infrastructure/DropZone2D.cs) |
| 인스펙터와 편집기 | [속성과 직렬화](system/infra/공용유틸리티.md) | 런타임은 [Shared/Infrastructure](../../Assets/Game/Shared/Infrastructure), 에디터는 [Editor/Shared](../../Assets/Editor/Shared) |

## 콘텐츠와 제작 자료

[Content](../../Assets/Game/Content)의 `Tatica.Content`는 엔진이 없어도 읽을 수 있는 정의를 제공한다. 각 기능의 `Infrastructure`는 `Tatica.Content.Unity`에 속하며 ScriptableObject와 변환을 담당한다. 실제 에셋은 [소유자별 연결](refactoring/architecture.md#폴더-구조)을 따른다.

| 정의를 바꿀 때 | 설정과 변환 | 원본 |
|---|---|---|
| [소환술사](../../Assets/Game/Content/Summoners) | 편성, 소환술사, 심상과 소환수 목록 | [Summoners](../../Assets/Game/Summoners) |
| [유닛과 출전 구성](../../Assets/Game/Content/Units) | 능력치, 가격, 역할군, 스킬 참조 | [Summons](../../Assets/Game/Summons), [Invaders](../../Assets/Game/Invaders), [공용 수치표](../../Assets/Game/Content/Units/StatTables) |
| [전장](../../Assets/Game/Content/Battlefields) | 회차, 스폰, 엑스트라와 보상 | [Battlefield.asset](../../Assets/Game/Content/Battlefields/Battlefield.asset) |
| [스킬](../../Assets/Game/Content/Skills) | 계수, 동작과 공용 정의 | [Skills](../../Assets/Game/Skills) |
| [시너지](../../Assets/Game/Content/Synergies)와 [상태효과](../../Assets/Game/Content/Effects) | 시너지 종류, 단계, 특성 등록과 효과 표시 | [특성과 독립 항목](../../Assets/Game/Synergies), [소환술사별 심상](system/시너지.md#항목별-구현) |
| [경제](../../Assets/Game/Content/Economy)와 [터미널](../../Assets/Game/Content/SummonTerminal) | 수입, 배치 한도와 성급 확률 | 각 기능의 데이터 폴더 |

## 전장에 속한 코드

- 상태효과의 등록·해제와 사건 반응은 [Battle/Effects](../../Assets/Game/Battle/Effects)에 둔다. [효과별 구현](system/infra/StatusEffect.md)은 사건 값과 행동 계약을 사용한다.
- 말풍선과 연출 대기열은 [Battle/Hud/Presentation](../../Assets/Game/Battle/Hud/Presentation)에 둔다. 다른 화면은 [각 기능의 Presentation](system/전투UI.md)에서 찾는다.
- 게임 규칙은 [전장 기능](battlefield-architecture-map.md)이 소유한다. 공용 리스너가 라운드나 유닛 상태를 결정하지 않는다.

[문서 인덱스](index.md) · [어셈블리 참조 방향](refactoring/assembly-boundaries.md#3-최종-참조-방향)
