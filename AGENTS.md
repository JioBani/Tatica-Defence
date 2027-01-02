# Tatica Defence

- 코드 탐색은 [문서 인덱스](Claude/docs/index.md)에서 시작한다. 현재 동작은 관련 코드와 Unity 에셋에서 확인한다.
- 파일을 추가하거나 옮길 때 [아키텍처의 폴더 구조](Claude/docs/refactoring/architecture.md#폴더-구조)에서 소유자와 경로를 먼저 결정한다. 실제 진입점은 [전장 맵](Claude/docs/battlefield-architecture-map.md)과 [공통 기반 맵](Claude/docs/common-architecture-map.md)에서 찾는다.
- 직접 관리하는 기존 코드와 신규 코드는 [명명 규칙](Claude/docs/refactoring/naming.md)과 [C# 코드 컨벤션](Claude/code%20convention/code%20convention.md)을 따른다.
- 의존성은 [설계 원칙](Claude/docs/refactoring/design-principles.md)을 따른다. 이관 시 파일별 .meta와 GUID, 직렬화 참조를 보존하고 관련 테스트와 문서 경로를 갱신한다.
- main·구현·리뷰 역할 분담은 [워커 운영](Claude/docs/refactoring/README.md#워커-운영)을 따른다.
- `Claude/archive/`와 단계별 이관 보고서는 과거 기록이다. 현행 기준과 검증 방법은 [개발 표준](Claude/docs/refactoring/development-standard.md)에서 확인한다.
