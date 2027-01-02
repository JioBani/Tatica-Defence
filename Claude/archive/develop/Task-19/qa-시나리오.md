# Task-19 — QA 시나리오 (라이브 Play 종단 검증)

> 대상: 웨이브 프리뷰 침략자 유닛 정보 창 (DoD-S1/S2/S3). 실행 매체: UnityMCP `execute_code`(QaApi/GlobalEventBus/Selectable2D 실경로 구동) + `qa_call`(관측·Screenshot) + `manage_editor`(Play 제어).
>
> **엔드포인트 보완 사유(조용한 스킵 아님)**: qa-spec.json에는 (a) 웨이브 프리뷰 침략자 클릭, (b) StatInfoPanel 상태 관측 커맨드가 **없다**. 따라서 QA 게이트웨이(GetBattleState/Screenshot)를 1순위로 쓰되, 클릭→신호→패널 검증은 `execute_code`로 실제 `Selectable2D.OnPointerClick`(IPointerClickHandler) 파이프라인을 태우고 리플렉션으로 패널 내부 상태를 관측해 보완한다.

## 전제

- 씬: `Assets/Scenes/Battle/Battle.unity`, Play 진입 직후 라운드1 **Maintenance** 페이즈(자동). `RoundInfoViewer.OnStateEnter(Maintenance)`가 프리뷰 침략자(진짜 Aggressor `Unit` + `AggressorPreview`)를 스폰.
- 대상 침략자: `공뇽` (Aggressor(Clone)), 스킬 `불화살`.

## 스텝 (행동 → 관측 → 판정)

1. `manage_editor{play}` → `GetBattleState` : phase=Maintenance 확인.
2. **정적 카탈로그** (execute_code): 프리뷰 침략자 컴포넌트/데이터 및 StatInfoPanel 스킬 필드 배선 관측.
   - 판정: 침략자에 `Selectable2D` + 트리거 `Collider2D` 존재, `UnitLoadOutData`/`Skill` 도달; 패널의 skillSection/skillIconImage/skillNameText/skillDescriptionText/illustrationImage 모두 할당.
3. **DoD-S1 (클릭→신호)** (execute_code): `OnObjectSelectedEvent` 프로브 구독 → 침략자 `Selectable2D.OnPointerClick`(좌클릭·비드래그) 실행 → 프로브 수신 검사 후 구독 해제.
   - 판정: `probeFired==true` && `SelectedObject == 침략자 GameObject` && `ScreenPosition` 전달.
4. **DoD-S2 (개창+일러스트+최종능력치)** (execute_code, 리플렉션): 패널 `activeSelf`, `_currentUnit`, `illustrationImage.sprite`, `_spawnedCells`(스탯셀) 관측.
   - 판정: 패널 active, `_currentUnit==침략자 Unit`, 스탯셀 10개(상단6+하단4) 최종값 렌더. 일러스트는 `def.Illustration`와 동일 참조.
5. **DoD-S3 (스킬 표시)** (execute_code, 리플렉션): `skillSection.activeSelf`, `skillNameText/DescriptionText/IconImage`를 스킬 정의와 대조.
   - 판정: 섹션 active, 이름/설명/아이콘 == `SkillDefinitionData.DisplayName/Description/Icon`.
6. **위치(표시) 근본원인** (execute_code): `PositionAt` 입력 재현 — `Camera.main.WorldToScreenPoint`, `ScreenPointToLocalPointInRectangle`에 null vs Main Camera 대조, canvas.renderMode.
   - 판정: null 카메라 산출값이 화면 밖인지, 올바른 카메라 시 화면 안인지.
7. **채증**: `qa_call Screenshot`(월드+UI 최종 프레임), `manage_camera screenshot`.
8. **정리**: `Time.timeScale=1`·`isPaused=false` 복원 → `manage_editor{stop}` → editor_state로 `is_playing=false`·`is_paused=false` 확인.

## 재현용 execute_code 요지 (CodeDom/C# 6 — using·로컬함수 불가, 완전수식명+람다 getter 사용)

- 리플렉션 getter: `System.Func<object,string,object> Get`(property→field 순).
- S1 프로브: `Common.Scripts.GlobalEventBus.GlobalEventBus.Subscribe<Common.Scripts.GlobalEventBus.OnObjectSelectedEvent>(probe)` → `((UnityEngine.EventSystems.IPointerClickHandler)sel).OnPointerClick(ped)` (ped.button=Left, position==pressPosition) → Unsubscribe.
- 위치 재현: `RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRT, screenPos, null/Camera.main, out local)`.

(전체 스크립트 본문·관측 스냅샷 원문은 `qa-실행로그.md` 참조.)
