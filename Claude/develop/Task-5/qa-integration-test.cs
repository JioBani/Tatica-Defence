// QA 결정적 통합 테스트 — Task-5 최근접 타겟 우선순위
// 실행: Unity MCP execute_code (compiler auto→codedom/C#6). 전장 Play 상태에서, 검증할 석궁병(원거리) 1기를
//       PlaceUnit 로 배치한 뒤 그 unit GameObject instanceId 를 아래 -36900 자리에 넣어 실행한다.
// 방식: Time.timeScale=0 프리즈 상태에서 실제 Attacker 컴포넌트의 진짜 메서드 경로를 제어 입력으로 구동.
//       실제 Victim 3개를 거리 3/1/2 로 배치(최근접이 목록 첫 번째가 아니게) → DoD-S1/S2 + 배선 + 비교체 가드 판정.
//       종료 시 위치/fraction/상태/리스트/victim/timeScale 전부 원복(try/finally).
// 판정: A=DoD-S1(TryAcquireTarget 최근접), B=DoD-S2(OnStateRun 다운→다음최근접),
//       C=비교체 가드(OnTriggerEnter2D, 보유 중 더 가까운 진입 무시), D=사거리 이탈 재선정(OnTriggerExit2D).
//       (별도 실행) E=최초 획득 배선(OnTriggerEnter2D, 타겟 없을 때 획득) — 로그 참조.
// ※ codedom 제약: using 지시문 금지(전부 완전수식명), 로컬함수 금지(Func 람다 사용).

var VT = typeof(Scenes.Battle.Feature.Units.Attackables.Victim);
var attackers = UnityEngine.Object.FindObjectsByType<Scenes.Battle.Feature.Units.Attackers.Attacker>(UnityEngine.FindObjectsSortMode.None);
Scenes.Battle.Feature.Units.Attackers.Attacker atk=null;
for(int i=0;i<attackers.Length;i++){var a=attackers[i]; if(a.Unit!=null && a.Unit.gameObject.GetInstanceID()==-36900){atk=a;break;}}
if(atk==null) return "NO_ATTACKER";
var T=atk.GetType();
var BF=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance;
System.Func<System.Type,string,System.Reflection.FieldInfo> getF = (ty,nm)=>{ var cur=ty; while(cur!=null){ var f=cur.GetField(nm, BF|System.Reflection.BindingFlags.DeclaredOnly); if(f!=null) return f; cur=cur.BaseType;} return null; };
var fList=getF(T,"_victimsInRange");
var fVic=getF(T,"_victim");
var mTry=T.GetMethod("TryAcquireTarget",BF);
var mEnter=T.GetMethod("OnTriggerEnter2D",BF);
var mExit=T.GetMethod("OnTriggerExit2D",BF);
var fFrac=getF(atk.Unit.GetType(),"fraction");
object aggVal=System.Enum.Parse(fFrac.FieldType,"Aggressor");
var log=new System.Collections.Generic.List<string>();
int[] enterCount=new int[1]; int[] exitCount=new int[1];
System.Action<Scenes.Battle.Feature.Units.Attackables.Victim> onE=(vv)=>{enterCount[0]++;};
System.Action<Scenes.Battle.Feature.Units.Attackables.Victim> onX=(vv)=>{exitCount[0]++;};
var vics=UnityEngine.Object.FindObjectsByType<Scenes.Battle.Feature.Units.Attackables.Victim>(UnityEngine.FindObjectsSortMode.None);
var cands=new System.Collections.Generic.List<Scenes.Battle.Feature.Units.Attackables.Victim>();
for(int i=0;i<vics.Length && cands.Count<3;i++){ if(vics[i].Unit!=atk.Unit) cands.Add(vics[i]); }
if(cands.Count<3) return "NEED_3_VICTIMS got="+cands.Count;
var c1=cands[0]; var c2=cands[1]; var c3=cands[2];
float savedTS=UnityEngine.Time.timeScale;
var origVic=fVic.GetValue(atk);
var origListItems=new System.Collections.Generic.List<object>();
{ var il=(System.Collections.IList)fList.GetValue(atk); for(int i=0;i<il.Count;i++) origListItems.Add(il[i]); }
var savedPos=new UnityEngine.Vector3[3]{c1.transform.position,c2.transform.position,c3.transform.position};
var savedFrac=new object[3]{fFrac.GetValue(c1.Unit),fFrac.GetValue(c2.Unit),fFrac.GetValue(c3.Unit)};
var ascC2=c2.Unit.ActionStateController; var fCur=getF(ascC2.GetType(),"_currentState");
object savedC2State=fCur.GetValue(ascC2);
System.Func<string> snap=()=>{ var s=new System.Text.StringBuilder(); var cv=(Scenes.Battle.Feature.Units.Attackables.Victim)fVic.GetValue(atk); s.Append("victim=").Append(cv==null?"NULL":("#"+cv.gameObject.GetInstanceID())); s.Append(" list=["); var il=(System.Collections.IList)fList.GetValue(atk); for(int i=0;i<il.Count;i++){ var vv=(Scenes.Battle.Feature.Units.Attackables.Victim)il[i]; if(vv==null){s.Append("NULL,");continue;} s.Append("#").Append(vv.gameObject.GetInstanceID()).Append("@").Append(UnityEngine.Vector2.Distance((UnityEngine.Vector2)atk.transform.position,(UnityEngine.Vector2)vv.transform.position).ToString("F2")).Append("(").Append(vv.Unit.ActionStateController.CurrentState.ToString()).Append("),"); } s.Append("]"); return s.ToString(); };
try{
  UnityEngine.Time.timeScale=0f;
  atk.OnTargetEnter+=onE; atk.OnTargetExit+=onX;
  fFrac.SetValue(c1.Unit,aggVal); fFrac.SetValue(c2.Unit,aggVal); fFrac.SetValue(c3.Unit,aggVal);
  var O=atk.transform.position;
  c1.transform.position=O+new UnityEngine.Vector3(3f,0f,0f);
  c2.transform.position=O+new UnityEngine.Vector3(1f,0f,0f);
  c3.transform.position=O+new UnityEngine.Vector3(2f,0f,0f);
  var il=(System.Collections.IList)fList.GetValue(atk); il.Clear(); il.Add(c1); il.Add(c2); il.Add(c3);
  fVic.SetValue(atk,null); enterCount[0]=0; exitCount[0]=0;
  mTry.Invoke(atk,null);
  var vA=(Scenes.Battle.Feature.Units.Attackables.Victim)fVic.GetValue(atk);
  log.Add("A[DoD-S1]: "+((vA!=null&&vA.gameObject.GetInstanceID()==c2.gameObject.GetInstanceID()&&enterCount[0]==1)?"PASS":"FAIL")+" "+snap());
  fCur.SetValue(ascC2, Scenes.Battle.Feature.Units.ActionStates.ActionStateType.Downed);
  enterCount[0]=0; exitCount[0]=0;
  ((Common.Scripts.StateBase.IStateListener<Scenes.Battle.Feature.Units.ActionStates.ActionStateType>)atk).OnStateRun(Scenes.Battle.Feature.Units.ActionStates.ActionStateType.Attack);
  var vB=(Scenes.Battle.Feature.Units.Attackables.Victim)fVic.GetValue(atk);
  log.Add("B[DoD-S2 OnStateRun]: "+((vB!=null&&vB.gameObject.GetInstanceID()==c3.gameObject.GetInstanceID()&&exitCount[0]==1&&enterCount[0]==1)?"PASS":"FAIL")+" "+snap());
  c1.transform.position=O+new UnityEngine.Vector3(0.5f,0f,0f);
  enterCount[0]=0;
  mEnter.Invoke(atk,new object[]{ c1.GetComponent<UnityEngine.Collider2D>() });
  var vC=(Scenes.Battle.Feature.Units.Attackables.Victim)fVic.GetValue(atk);
  log.Add("C[no-switch guard]: "+((vC!=null&&vC.gameObject.GetInstanceID()==c3.gameObject.GetInstanceID()&&enterCount[0]==0)?"PASS":"FAIL")+" "+snap());
  enterCount[0]=0; exitCount[0]=0;
  mExit.Invoke(atk,new object[]{ c3.GetComponent<UnityEngine.Collider2D>() });
  var vD=(Scenes.Battle.Feature.Units.Attackables.Victim)fVic.GetValue(atk);
  log.Add("D[range-exit OnTriggerExit2D]: "+((vD!=null&&vD.gameObject.GetInstanceID()==c1.gameObject.GetInstanceID()&&exitCount[0]==1&&enterCount[0]==1)?"PASS":"FAIL")+" "+snap());
}
catch(System.Exception ex){ log.Add("EXCEPTION: "+ex.Message); }
finally{
  try{ atk.OnTargetEnter-=onE; atk.OnTargetExit-=onX; }catch{}
  try{ fCur.SetValue(ascC2,savedC2State); }catch{}
  try{ c1.transform.position=savedPos[0]; c2.transform.position=savedPos[1]; c3.transform.position=savedPos[2]; }catch{}
  try{ fFrac.SetValue(c1.Unit,savedFrac[0]); fFrac.SetValue(c2.Unit,savedFrac[1]); fFrac.SetValue(c3.Unit,savedFrac[2]); }catch{}
  try{ var il=(System.Collections.IList)fList.GetValue(atk); il.Clear(); for(int i=0;i<origListItems.Count;i++) il.Add(origListItems[i]); fVic.SetValue(atk,origVic); }catch{}
  try{ UnityEngine.Time.timeScale=savedTS; }catch{}
}
return string.Join("\n",log.ToArray());
