# Tatica Defence 작업 안내

프로젝트 공통 기준은 [AGENTS.md](AGENTS.md)에 모았다. [개발 문서](Claude/docs/index.md)에서 작업할 기능을 찾고 해당 기능의 코드·에셋과 시험을 대조한다. 기획 범위는 [기능 트리](Claude/docs/ur/game-system.md)에서 확인한다.

기능이나 공개 계약을 바꿀 때 해당 시스템 설명을 갱신한다. 진입점이 바뀌면 인덱스와 관련 코드 맵을 함께 고친다. 폴더 기준은 [아키텍처](Claude/docs/refactoring/architecture.md#폴더-구조)에서 관리한다.

## 개발 환경

Unity 버전은 [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt)에서 확인한다. C#, UniTask, Input System, URP를 사용한다. 전장 진입 씬은 `Assets/Scenes/Battle/Battle.unity`다. Unity 연동부에서 비동기 작업에 UniTask를 사용하고 Domain과 Application은 Unity에 의존하지 않게 한다.

### Git 작업

기준 브랜치는 `main`이다. 변경은 별도 작업 브랜치에서 진행한다. 티켓이 있는 작업은 `TACD-{번호}`로 추적하고, 티켓 없는 작업은 목적을 드러내는 브랜치 이름을 쓴다.

## 구현 기준

규칙과 수명, 상태 변경, 이벤트 통지, 에셋 사용은 [공통 설계 원칙](Claude/docs/refactoring/design-principles.md)을 따른다. Unity 연동부는 반복 생성하는 객체의 풀을 초기화 시 주입받고, 반환·종료 시 예약·구독과 비동기 작업을 정리한다.
