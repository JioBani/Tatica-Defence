# 프로젝트 개발 안내

[문서 인덱스](../../Claude/docs/index.md)에서 기능별 진입점을 찾는다. 공통 설계와 작업 방식은 [개발 기준](../../Claude/docs/refactoring/README.md)에서 관리한다.

## Unity 작업

- Unity 버전은 [ProjectVersion.txt](../../ProjectSettings/ProjectVersion.txt)에서 확인한다. 씬·프리팹·에셋을 에디터에서 다룰 때는 사용 가능한 Unity MCP 도구를 우선한다. 대상 프로젝트와 세션을 확인하고 사용자의 작업과 입력을 방해하지 않는다.
- 스크립트 변경은 [코드 컨벤션](../../Claude/code%20convention/code%20convention.md)을 따른다. 컴파일, 테스트와 실제 확인 범위를 [개발 표준](../../Claude/docs/refactoring/development-standard.md#5-검증-기준)에 따라 기록한다.
- TextMeshPro의 기본 폰트는 [Maplestory Bold SDF](../../Assets/TextMesh%20Pro/Fonts/Maplestory%20Bold/Maplestory%20Bold%20SDF.asset)다.

## 이전 결정 확인

티켓 번호를 알면 `git log --grep="TACD-번호" --oneline`과 [작업 기록](../../Claude/archive/README.md)에서 근거를 확인한다. 파일의 변경 이유는 `git log --follow -- <경로>`로 추적한다.
