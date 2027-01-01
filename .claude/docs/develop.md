# 개발 지침

## Unity 작업 시 도구 사용 기준

### 스크립트 작업
- 스크립트 생성: MCP `create_script`를 사용한다.
- 스크립트 내용 편집: Claude 기본 도구(`Read`/`Edit`/`Write`)를 사용한다.
- 편집 후 MCP `refresh_unity` + `read_console`로 컴파일 결과를 확인한다.

### UI 기본 폰트
- TextMeshPro 사용 시 기본 폰트는 **Maplestory Bold SDF** (`Assets/TextMesh Pro/Fonts/Maplestory Bold/Maplestory Bold SDF.asset`)를 사용한다.

### Unity Editor 조작: MCP 우선 사용
GameObject, 컴포넌트, 에셋, 씬 등 Unity Editor 조작은 반드시 MCP 도구를 우선 사용한다.

- GameObject 생성/수정/삭제: `manage_gameobject`
- 컴포넌트 추가/제거/속성 변경: `manage_components`
- 에셋 관리: `manage_asset`
- 머티리얼/텍스쳐/셰이더: `manage_material`, `manage_texture`, `manage_shader`
- 프리팹: `manage_prefabs`
- 씬 관리: `manage_scene`
- 콘솔 확인: `read_console`
- 에디터 제어 (Play/Pause/Stop): `manage_editor`

## 아키텍처

[승인된 아키텍처](../../Claude/docs/refactoring/architecture.md)와 [코드 컨벤션](../../Claude/code%20convention/code%20convention.md)을 따른다. [리팩토링 계획서](../../Claude/docs/refactoring/README.md#워커-운영)에서 역할별 워커 기준을 확인한다.

## 코드 맥락 파악

- 코드의 설계 의도나 변경 이유가 불분명할 때, `git log -- <파일경로>`로 커밋 메시지를 확인한다.
- 코드베이스 탐색 시 관련 Jira 티켓 번호를 알고 있다면, 키워드 검색보다 **git log 기반 탐색을 우선**한다.
  - `git log --grep="TACD-XXX" --oneline`으로 해당 티켓의 커밋 목록을 먼저 확인한다.
  - 커밋에서 변경된 파일을 `git show --stat <커밋해시>`로 파악한 뒤, 관련 파일을 읽는다.
  - 이 방법이 키워드 기반 Grep/Glob보다 정확하고 빠르다.
- **서브에이전트로 코드베이스를 탐색할 때는 `/explore-code` 스킬을 사용한다.** 아키텍처 맵 활용과 Git 기반 탐색이 포함되어 기본 탐색보다 효율적이다.

[명명 규칙](../../Claude/docs/refactoring/naming.md)에서 프로젝트 용어와 네임스페이스를 확인한다. 주석, 중괄호와 조기 반환은 [코드 컨벤션](../../Claude/code%20convention/code%20convention.md#작성-기준)을 따른다.
