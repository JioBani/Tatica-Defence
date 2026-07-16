# Task-19 — QA 실행 로그 (관측 스냅샷 원문)

- 실행 일시: 2026-07-17
- Unity: `Tatica Defence@70cf0f5e` (6000.4.5f1), 씬 Battle.unity
- Play: MCP `manage_editor{play}` 진입 → 검증 → `{stop}` 반납 (종료 시 is_playing=false, is_paused=false 확인).

---

## 스텝 1 — Play 진입 + 전장 상태
```
GetBattleState => {phase:"Maintenance", round:1, livesLeft:3, mana:1000, placementLimit:3}
```
판정: Maintenance 진입, 프리뷰 스폰 조건 충족. ✅

## 스텝 2 — 정적 카탈로그 (침략자 + 패널 배선)
```
=== StatInfoPanel === go=StatInfoPanel activeSelf=False
  skillSection -> GameObject ok
  skillIconImage -> Image ok
  skillNameText -> TextMeshProUGUI ok
  skillDescriptionText -> TextMeshProUGUI ok
  illustrationImage -> Image ok
=== Preview invaders count=1 ===
[#0] go=Aggressor(Clone) active=True
   comps=Transform,SpriteRenderer,Rigidbody2D,CircleCollider2D,Poolable,Unit,ActionStateController,Selectable2D,Animator,UnitAnimator,Aggressor,Mover,AggressorPreview,
   Selectable2D=True Collider2D=CircleCollider2D(trigger=True)
   DisplayName=공뇽 Skill: name=불화살 | desc=불화살 | icon=set  StatSheet=present
```
판정: 침략자에 Selectable2D + 트리거 Collider2D, 스킬 도달; 패널 스킬 4필드 + illustrationImage 모두 할당. ✅

## 스텝 3 — DoD-S1 (클릭 → 선택 신호) + 데이터 특성화
```
invader def.Illustration id=0 (0=null)   def.Icon id=58276
panelActiveBefore=True
DoD-S1: probeFired=True  SelectedObject==invader? True  screenPos=(512.00, 384.00)
```
판정: 실제 `Selectable2D.OnPointerClick`이 `OnObjectSelectedEvent`를 **침략자 대상으로 발행**(독립 프로브 수신). ✅ (DoD-S1 통과)
※ 데이터 특성화: **공뇽 침략자 자산 `Illustration=null`**(Icon만 설정) → 스텝 6에서 표시 영향 확인.

## 스텝 4·5 — DoD-S2/S3 (개창 + 최종능력치 + 스킬) 리플렉션 관측
```
panel.activeSelf=True
_currentUnit==invaderUnit? True (currentNull=False)
illustrationImage.sprite==def.Illustration? True (둘 다 null; instanceId 0==0)
statCells count=10
  cell#0 [체력][10000]      cell#1 [공격력][100]     cell#2 [방어력][0%]
  cell#3 [공격속도][1.00]    cell#4 [스킬 쿨타임 감소][0%]  cell#5 [사거리][1.00]
  cell#6 [이동속도][3.00]    cell#7 [치명타 확률][0%]  cell#8 [치명타 피해 배수][1.5x]
  cell#9 [입히는 피해 증가][0%]
skillSection.activeSelf=True
skillNameText='불화살' expected='불화살'
skillDescriptionText='불화살' expected='불화살'
skillIconImage.sprite==skill.Icon? True  iconSet=True
```
판정:
- DoD-S2 개창+대상: 패널 active, _currentUnit==침략자. ✅
- DoD-S2 최종능력치: 스탯셀 10개 최종값 렌더. ✅
- DoD-S2 일러스트: 바인딩은 정상(sprite==def.Illustration)이나 **자산 Illustration=null → 사진 공백**(콘텐츠 갭, 스텝3).
- DoD-S3 스킬: 섹션 active + 이름/설명/아이콘 == 스킬 정의. ✅ (DoD-S3 통과)

## 스텝 6 — 표시(위치) 근본원인 재현
```
panel.anchoredPosition = (66236.45, 33985.09)   sizeDelta=(160,158)   ← 화면 밖
canvas.renderMode = ScreenSpaceCamera   worldCamera = Main Camera   Screen = 1800x810
canvasRT.rect size=(800,360) pivot=(0.5,0.5)

invader worldPos=(2.50,3.00,0.00) -> WorldToScreenPoint=(1206.82, 621.00)  ← 화면 안
ScreenPointToLocalPointInRectangle(canvasRT, screenPos, NULL cam) = (65826.45, 33805.09)  ← 코드가 쓰는 경로
ScreenPointToLocalPointInRectangle(canvasRT, screenPos, Main Camera) = (136.36, 96.00)    ← 올바른 경로
pos(nullcam)=(66226.45, 33985.09)  pos(maincam)=(536.36, 276.00)
```
판정: `StatInfoPanel.PositionAt()`가 **ScreenSpaceCamera 캔버스에 null 카메라**를 전달 → 화면 밖 좌표 산출(실측 anchoredPosition과 일치). 올바른 카메라 전달 시 화면 안(536,276). **정보창 active·바인딩 정상이나 비가시.**
- Task-19 미변경: `git diff main -- StatInfoPanel.cs` = 스킬 필드 4개 + `BindSkill` + SyncDisplay 1줄 호출뿐. `PositionAt`/`Show`/`OnObjectSelected` 무수정.
- 단일 공용 패널(count=1) → 디펜더 등 모든 유닛 동일 경로. **선재 결함, Task-19 회귀 아님.**

## 스텝 7 — 채증(스크린샷)
- `QA_Screenshots/qa_20260717_043658_960.png` — 침략자 선택 상태(패널 off-screen이라 미가시, 프리뷰 공뇽 x2 상단 중앙).
- `Assets/Screenshots/Task19_invader_infopanel_open.png` — 동일(카메라 렌더, 오버레이 제외).
- (참고) 임시로 anchoredPosition을 (546,276)로 옮겨 재촬영 시도했으나 열린 터미널/캔버스 정렬로 클린 가시화 실패 — Play-mode 한정 변경, Stop으로 폐기. 데이터-레벨 증명(스텝4·5)으로 대체.

## 스텝 8 — 정리
```
pre-stop: Time.timeScale=1, isPaused=false 복원
manage_editor{stop} => Exited play mode
editor_state: is_playing=false, is_paused=false, phase=idle  ✅ 반납 완료
```
※ 세션 중 `isPaused=True` 잔류 관측(진입/QA 하네스 유래 추정, Pause/RunUntil 미호출). 검증은 전부 동기(이벤트·바인딩)라 무영향. Stop으로 원복.

## 부수 관측 (Task-19 무관, QA 하네스/데이터)
- `GetTerminalState` slots=[] (터미널 시각 후보 4개와 불일치), `SummonUnit`/`Reroll` 실패("Reroll 거부 mana=0/2" — GetBattleState mana=1000과 불일치). → 디펜더 라이브 채취 불가, 위치 결함은 단일 공용 패널+수학 재현으로 확정.
- 게임 코드 런타임 에러 0(콘솔 error 없음, 컴파일 warning은 선재·무관).

---

# 재검증 (impl QA-1/QA-2 수정분) — 2026-07-17

impl 수정: ① `PositionAt`가 캔버스 렌더모드에 맞는 이벤트 카메라 전달(Overlay=null, else worldCamera), Awake에 `_canvas` 저장. ② `SyncDisplay`가 `Illustration != null ? Illustration : Icon` 폴백, `illustrationImage.preserveAspect=true`.

## R-1 — 침략자 재검증 (동일 시나리오 스텝3~6)
```
S1: probeFired=True  SelectedObject==invader? True
panel active=True  anchoredPosition=(546.36, 276.00)  (Screen 1800x810)
panel screen rect: BL=(1229.32,265.50) TR=(1589.32,621.00) -> onScreen=True   ← QA-1 닫힘 (이전 (66236,33985) 화면밖)
def.Illustration id=0  def.Icon id=58276
illustrationImage.sprite id=58276 ==Icon? True ==Illustration? False   ← QA-2 아이콘 폴백
illustrationImage.preserveAspect=True
skillSection.active=True name='불화살' iconMatch=True   statCells=10
```
스크린샷: `QA_Screenshots/qa_20260717_045905_421.png` — 정보창 화면 안 실가시(헤더 공뇽 + 아이콘 폴백 초상 왜곡없음 + 스탯 + 불화살 스킬 섹션). ✅

## R-2 — 디펜더 회귀 (공용 패널)
```
defender="중갑전사"(01_blue_heavy_tank), hasSelectable2D=True, Illustration id=57732(SET), Skill=set
probeFired=True SelectedObject==defender? True
panel active=True _currentUnit==defender? True  anchoredPosition=(298.89,197.00)
panel screen rect BL=(672.50,0.00) TR=(1032.50,443.25) onScreen=True   ← 회귀 없음
illustration sprite id=57732(==실 Illustration, 폴백 아님) preserveAspect=True
statCells=10 skillSection.active=True
```
스크린샷: `QA_Screenshots/qa_20260717_050040_525.png` — 디펜더 정보창 화면 안 실가시(실 일러스트 초상 + 스탯 + 스킬). ✅

## R-3 — 아이콘 폴백 왜곡
- 침략자(R-1): 일러스트=null → Icon(58276) 폴백, preserveAspect=true로 초상 왜곡 없이 렌더(스크린샷 확인). ✅

## 정리
```
temp defender despawn + panel Hide + isPaused=false/timeScale=1 복원
manage_editor{stop} => Exited play mode; editor_state: is_playing=false, is_paused=false, idle; 콘솔 error 0
```

## 재검증 판정
- QA-1(정보창 화면 밖): **해소** — 침략자·디펜더 모두 anchoredPosition 화면 안, 스크린샷 실가시. DoD-S2 "표시" 라이브 닫힘.
- QA-2(침략자 사진 공백): **해소(잠정 우아한 상태)** — 일러스트 null → Icon 폴백 + preserveAspect, 왜곡 없이 렌더. 정식 침략자 일러스트 authoring은 별건 콘텐츠 이관(채워지면 자동 승급).
- 회귀 없음: 디펜더 정보창 화면 안 정상 표시(실 일러스트).
- **신규 지적 0.**
