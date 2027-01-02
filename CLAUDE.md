# Tatica Defence 작업 안내

코드 탐색 전에 [문서 인덱스](Claude/docs/index.md)에서 해당 기능을 찾는다. 파일을 추가하거나 옮길 때는 [아키텍처의 폴더 구조](Claude/docs/refactoring/architecture.md#폴더-구조)가 기준이다. 현재 코드에서 실제 동작과 참조를 확인한다. 이관 전 클래스 맵의 경로는 기존 파일을 찾는 데 쓴다.

- 기획 범위가 필요할 때 [사용자 기능 계층](Claude/docs/ur/game-system.md)을 보고, 작업하는 기능의 시스템 문서만 읽는다.
- 직접 관리하는 기존 코드와 신규 코드는 [명명 규칙](Claude/docs/refactoring/naming.md)과 [C# 코드 컨벤션](Claude/code%20convention/code%20convention.md)을 따른다.
- 모듈·계층 의존성은 [설계 원칙](Claude/docs/refactoring/design-principles.md), 라운드·효과는 [전용 설계](Claude/docs/refactoring/round-and-effect-hooks.md), main·구현·리뷰 역할 분담은 [워커 운영](Claude/docs/refactoring/README.md#워커-운영)을 따른다.
- 변경한 코드와 관련된 탐색 경로를 갱신한다. 폴더 규칙은 아키텍처 문서에서만 관리한다.

> 문서화·유지는 modular-workflow 스킬을 사용한다:
> - 시스템 문서 신규: `/tatica-context-doc new <코드경로>`
> - 시스템 문서 최신화(커밋 변경점 반영): `/tatica-context-doc update <기준커밋>` — `기준커밋..HEAD` diff로 영향 문서를 동일 컨벤션으로 갱신
> - UR 계층: `/tatica-ur-hierarchy`

## 개발 환경

Unity 버전은 [ProjectVersion.txt](ProjectSettings/ProjectVersion.txt)에서 확인한다. C#, UniTask, Input System, URP를 사용한다. 전장 진입 씬은 `Assets/Scenes/Battle/Battle.unity`다. Unity 연동부에서 비동기 작업에 UniTask를 사용하고 Domain과 Application은 Unity에 의존하지 않게 한다.

### Git Workflow
- Main branch: `main`
- Feature branches: `TACD-{number}` (e.g., TACD-16)
- Always work on feature branches, not main

## 구현 기준

규칙과 수명, 상태 변경, 이벤트 통지, 에셋 사용은 [공통 설계 원칙](Claude/docs/refactoring/design-principles.md)을 따른다. Unity 연동부는 반복 생성하는 객체의 풀을 초기화 시 주입받고, 반환·종료 시 예약·구독과 비동기 작업을 정리한다.
