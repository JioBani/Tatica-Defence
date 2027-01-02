# Task-9 — 씬 UI 배선 자동화 가능성 검증 (실증 PoC)

> impl의 "execute_code 등으로 씬 UI + persistent onClick 을 코드로 완결할 수 있는가" 위임에 대한 **실제 Unity 에디터 실행 검증** 결과. 모든 결론은 연결된 Unity 인스턴스에서 `execute_code`로 실측함(compiler=codedom).

## ✅ 결론 (한 줄)

**가능하다.** `UnityEditor.Events.UnityEventTools.AddPersistentListener` 로 persistent onClick(UnityEvent) 배선이 되고, uGUI 계층 생성·TMP 폰트 지정·오브젝트 참조 설정도 `execute_code`로 전부 코드 완결된다. **CodeDom(C# 6)** 에서 동작 확인. 씬 저장 시 직렬화 유지됨(`m_PersistentCalls.m_Calls` 에 기록됨을 SerializedObject로 확인).

---

## 항목별 결과

### 1. execute_code로 persistent onClick 배선 — ✅ 성공 (실측)

**실행한 PoC**(임시 Button 생성 → persistent 리스너 등록 → 검증 → 정리):

```csharp
// execute_code (compiler=codedom). using 불가 → 전부 FQN, 본문 마지막 return.
UnityEngine.GameObject go = new UnityEngine.GameObject("MCP_PoC_Button_TEMP", typeof(UnityEngine.RectTransform));
System.Text.StringBuilder sb = new System.Text.StringBuilder();
try {
  UnityEngine.UI.Image img = go.AddComponent<UnityEngine.UI.Image>();
  UnityEngine.UI.Button btn = go.AddComponent<UnityEngine.UI.Button>();
  // 파라미터 없는 public void 인스턴스 메서드를 UnityAction으로
  UnityEngine.Events.UnityAction action = img.SetAllDirty;
  UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, action);
  int count = btn.onClick.GetPersistentEventCount();
  sb.Append("persistentCount=").Append(count);
  if (count > 0) {
    UnityEngine.Object target = btn.onClick.GetPersistentTarget(0);
    string method = btn.onClick.GetPersistentMethodName(0);
    sb.Append(" | target=").Append(target.GetType().FullName);
    sb.Append(" | method=").Append(method);
    UnityEditor.SerializedObject so = new UnityEditor.SerializedObject(btn);
    UnityEditor.SerializedProperty calls = so.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
    sb.Append(" | serializedCalls=").Append(calls.arraySize);
  }
} catch (System.Exception e) { sb.Append("EXC: ").Append(e.GetType().FullName).Append(": ").Append(e.Message); }
finally { UnityEngine.Object.DestroyImmediate(go); }
return sb.ToString();
```

**실측 반환**: `persistentCount=1 | target=UnityEngine.UI.Image | method=SetAllDirty | serializedCalls=1`

→ **해석**: (a) `AddPersistentListener`가 persistent 콜을 등록(`GetPersistentEventCount()==1`), (b) target/method 정확히 조회됨, (c) **`m_OnClick.m_PersistentCalls.m_Calls` 직렬화 배열에 실제로 1건 기록**(= 씬/프리팹 저장 시 그대로 직렬화되어 인스펙터에 노출됨. 런타임 `AddListener`(비직렬화)와 다름). 웹 문서도 동일 확인(AddPersistentListener는 직렬화되어 인스펙터 표시).

**실제 Task-9 적용 패턴** (임시 오브젝트가 아니라 실 오브젝트에, 저장까지):
```csharp
// 전제: ClearAndExitUiManager.cs 가 이미 생성·컴파일되어 어셈블리에 존재해야 함(아래 §순서 의존).
UnityEngine.GameObject mgrGo = /* 매니저 컴포넌트가 붙은 GameObject */;
Scenes.Battle.Feature.Ui.RoundInfos.ClearAndExitUiManager mgr =
    mgrGo.GetComponent<Scenes.Battle.Feature.Ui.RoundInfos.ClearAndExitUiManager>();
UnityEngine.UI.Button exitBtn = /* 버튼 GameObject */.GetComponent<UnityEngine.UI.Button>();
// 파라미터 없는 public void 메서드를 대상으로 (OnClickClearAndExit / OnClickConfirmExit / OnClickCancelExit)
UnityEditor.Events.UnityEventTools.AddPersistentListener(
    exitBtn.onClick, (UnityEngine.Events.UnityAction)mgr.OnClickConfirmExit);
// 저장(씬 오브젝트일 때)
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(mgrGo.scene);
UnityEditor.SceneManagement.EditorSceneManager.SaveScene(mgrGo.scene);
// 프리팹이면: PrefabUtility.SavePrefabAsset / 프리팹 스테이지 저장
return exitBtn.onClick.GetPersistentEventCount();
```

**제약(실 적용 시 반드시)**:
- 대상 메서드는 **public void, UnityEngine.Object(MonoBehaviour) 인스턴스 메서드**여야 함. 익명 델리게이트·람다 불가("class null does not derive from UnityEngine.Object" 에러). Task-9의 `OnClickClearAndExit/OnClickConfirmExit/OnClickCancelExit`가 **파라미터 없는 public void** 면 그대로 `(UnityAction)mgr.Method` 로 등록 가능.
- `AddPersistentListener` 는 문자열-메서드명 기반 public 오버로드가 없음 → **대상 타입이 컴파일되어 있어야** 메서드 그룹으로 델리게이트 생성 가능(§순서 의존).

### 2. SerializeField 오브젝트 참조 설정 — ✅ 성공 (코드), MCP도 가능

- **코드**: PoC에서 `btn.targetGraphic = btnImg;`(직렬화 참조)를 설정하고 `targetGraphicSet=True` 확인. 즉 execute_code로 SerializeField 참조 대입 후 저장하면 직렬화됨. `SerializedObject.FindProperty(...).objectReferenceValue = obj` 방식도 동일 가능.
- **MCP `manage_components set_property`**: 에셋 참조는 `{guid}`, 씬 오브젝트 참조는 인스턴스ID로 설정하는 게 기존 경로(요청자 예상대로 동작 가능). 단 **persistent onClick 만은 MCP set_property로 안 됨**(UnityEvent는 단순 프로퍼티가 아니라 m_PersistentCalls 구조체 배열 → AddPersistentListener 필요). 이 지점이 item 1이 별도로 필요한 이유.

### 3. uGUI 오브젝트 생성 자동화 (패널+버튼+TMP) — ✅ 성공 (실측)

**실행한 PoC**(패널 Image + 버튼(RectTransform+Image+Button) + TMP 텍스트 자식, TMP 폰트 지정):

```csharp
UnityEngine.GameObject root = new UnityEngine.GameObject("MCP_PoC_Panel_TEMP", typeof(UnityEngine.RectTransform));
UnityEngine.UI.Image bg = root.AddComponent<UnityEngine.UI.Image>();
UnityEngine.GameObject btnGo = new UnityEngine.GameObject("ConfirmButton", typeof(UnityEngine.RectTransform));
btnGo.transform.SetParent(root.transform, false);
UnityEngine.UI.Image btnImg = btnGo.AddComponent<UnityEngine.UI.Image>();
UnityEngine.UI.Button btn = btnGo.AddComponent<UnityEngine.UI.Button>();
btn.targetGraphic = btnImg;
UnityEngine.GameObject txtGo = new UnityEngine.GameObject("Label", typeof(UnityEngine.RectTransform));
txtGo.transform.SetParent(btnGo.transform, false);
TMPro.TextMeshProUGUI tmp = txtGo.AddComponent<TMPro.TextMeshProUGUI>();
tmp.text = "확인";
TMPro.TMP_FontAsset font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(
    "Assets/TextMesh Pro/Fonts/Maplestory Bold/Maplestory Bold SDF.asset");
if (font != null) tmp.font = font;
// ... 검증 후 DestroyImmediate(root)
```

**실측 반환**: `fontLoaded=True fontAssigned=Maplestory Bold SDF | rootChildren=1 btnChildren=1 targetGraphicSet=True tmpType=TextMeshProUGUI`

→ **해석**: 계층 생성·부모 부착(`SetParent(parent, false)` 로 RectTransform 유지)·Image/Button/TMP 컴포넌트 추가·**Maplestory Bold SDF 폰트 로드·지정** 모두 성공. `manage_gameobject`/`manage_components` 조합으로도 가능하나, **execute_code 단일 스크립트로 계층 전체를 원자적으로 구성**하는 편이 실용적(중간 상태 없음). Canvas 하위에 붙이려면 부모를 기존 Canvas Transform으로 지정.

### 4. 런타임 AddListener 대안 (마지막 수단) — 트레이드오프

- `button.onClick.AddListener(mgr.OnClickConfirmExit)` 를 매니저 `Awake`/`Start`에서 코드로 연결. **씬에 직렬화되지 않음**(인스펙터 미표시, GetPersistentEventCount=0).
- 장점: 인스펙터/씬 저장 불필요, 순수 코드. 단점: **프로젝트 UI 배선 관행(인스펙터 UnityEvent)과 불일치**, 버튼-핸들러 연결이 씬이 아닌 코드에 숨음, 참조를 코드가 알아야 함(GetComponent/SerializeField). item 1이 성공했으므로 **불필요** — persistent 방식을 권장.

---

## 순서 의존 (실 적용 필수 주의)

1. **먼저** `ClearAndExitUiManager.cs`(및 확인 다이얼로그 컴포넌트) 를 MCP `create_script`로 생성 → `refresh_unity` + `read_console`로 **컴파일 성공 확인**.
2. 컴파일된 뒤에야 execute_code에서 그 타입을 FQN으로 참조해 `GetComponent<...>()` + `(UnityAction)mgr.Method` 델리게이트 생성 가능. (미컴파일 상태면 타입 미존재로 execute_code 컴파일 실패.)
3. uGUI 계층 생성(item 3) → 매니저 컴포넌트 부착 → SerializeField 참조 배선(item 2) → persistent onClick 배선(item 1) → `MarkSceneDirty` + `SaveScene`.

## 실측 환경/제약 메모

- **compiler=codedom(C# 6)** 로 두 PoC 모두 성공. `using` 지시문 없이 전부 FQN, 제네릭 `AddComponent<T>()`·`LoadAssetAtPath<T>()` 사용 가능. 본문 마지막 `return`으로 결과 회수.
- `safety_checks=true`(기본)에서 `DestroyImmediate`·`AssetDatabase` 정상 동작(차단 안 됨).
- PoC는 **임시 오브젝트 생성→검증→DestroyImmediate**로 정리, 씬 미저장 → **원본 씬 파일 불변**(부작용 없음).
- persistent 등록의 직렬화 필드 경로: `m_OnClick.m_PersistentCalls.m_Calls`(Button). 다른 UnityEvent 필드는 각 컴포넌트의 직렬화명이 다름(예: 커스텀 UnityEvent 필드).

## 탐색 한계 / 미검증

- **실제 `ClearAndExitUiManager` 타입 대상 배선**: 아직 그 스크립트가 없어 SetAllDirty(UnityEngine.UI)로 메커니즘만 실증. 실 타입은 컴파일 후 동일 패턴으로 동작할 것(메서드 그룹 델리게이트 원리 동일)이나, 실 스크립트 생성·컴파일 후 1회 재확인 권장.
- **저장까지 포함한 end-to-end**: PoC는 비파괴를 위해 SaveScene을 실행하지 않음(`serializedCalls=1` 로 직렬화 데이터 존재는 확인). 실 적용 시 SaveScene 후 씬 재로드로 persistent 유지 최종 확인 권장.
- **파라미터 있는 콜(정적 인자)**: onClick(무인자)에는 무인자 메서드가 자연스러움. 만약 bool 등 정적 인자를 실어야 하면 `AddPersistentListener<T0>` 오버로드 별도 확인 필요(Task-9 메서드가 무인자면 불필요).

## 참고 (웹)
- [Unity Scripting API: Events.UnityEventTools.AddPersistentListener](https://docs.unity3d.com/ScriptReference/Events.UnityEventTools.AddPersistentListener.html) — 직렬화되어 인스펙터에 표시, MonoBehaviour 메서드 대상 필요.
- [unity-mcp Issue #653: Inspector Issues with button.onClick.AddListener](https://github.com/CoplayDev/unity-mcp/issues/653) — MCP에서 onClick 런타임 AddListener가 인스펙터에 안 뜨는 문제(= persistent 필요 근거).
- [Unity Discussions: Adding onClick listener in Editor script](https://discussions.unity.com/t/adding-onclick-listener-in-editor-script/569326)
