using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
public static class Review0708
{
 static Uncut.UncutGame G=>UnityEngine.Object.FindFirstObjectByType<Uncut.UncutGame>();
 static BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Call(string n,params object[] a)=>G.GetType().GetMethod(n,F).Invoke(G,a);
 static void Field(string n,object v)=>G.GetType().GetField(n,F).SetValue(G,v);
 static Uncut.CaseData C=>(Uncut.CaseData)G.GetType().GetField("C",F).GetValue(G);
 static System.Collections.Generic.IReadOnlyList<string> Held=>(System.Collections.Generic.IReadOnlyList<string>)G.GetType().GetProperty("evidence",F).GetValue(G);
 public static void Start(){for(int i=0;i<3;i++)Call("StartGame");}
 static void Pose(Vector3 p,Vector3 target){var fps=Camera.main.GetComponent<Uncut.UncutFirstPerson>();fps.enabled=false;Camera.main.transform.SetPositionAndRotation(p,Quaternion.LookRotation(target-p));}
 public static void Overall(){Call("GoDesk");Pose(new Vector3(0,1.65f,-1.2f),new Vector3(0,1.6f,3));}
 public static void Alternative(){Call("GoDesk");Pose(new Vector3(3.2f,1.65f,4.8f),new Vector3(-1,1.4f,1.4f));}
 public static void Window(){Call("GoDesk");Pose(new Vector3(-2.7f,1.65f,4),new Vector3(-2.7f,2.1f,5.6f));}
 public static void Walk(){Call("GoDesk");var monitor=GameObject.Find("ENV_Monitor_Main");Pose(new Vector3(-1.3f,1.65f,.4f), monitor.GetComponent<Collider>().bounds.center); var fps=Camera.main.GetComponent<Uncut.UncutFirstPerson>();var f=fps.GetType();var e=Camera.main.transform.eulerAngles;f.GetField("yaw",F).SetValue(fps,e.y);f.GetField("pitch",F).SetValue(fps,Mathf.DeltaAngle(0,e.x));fps.enabled=true;}
 public static void Monitor(){Camera.main.GetComponent<Uncut.UncutFirstPerson>().enabled=true;Call("SetTab","video");}
 public static void Discover(){Call("SetTab","video");Call("SeekVideo",2f);Field("markRect",(Rect?)new Rect(.4f,.45f,.16f,.2f));Call("MarkVideoMoment");}
 public static void Laptop(){Call("GoDesk");Call("SetTab","research");}
 public static void Research(){foreach(var id in new[]{"archive","staff","tally"}){Call("ConsumeAction",id);Call("CloseDialog");}}
 public static void Phone(){Call("GoDesk");Call("SetPhoneOpen",true,false);}
 public static void Board(){Call("SetPhoneOpen",false,true);Call("SetTab","board");}
 public static void Connect(){foreach(var pair in C.connections.Where(p=>Held.Contains(p.a)&&Held.Contains(p.b)).Take(3)){G.SelectPhysicalEvidence(pair.a);G.SelectPhysicalEvidence(pair.b);}}
 public static bool Timeline(){Call("SetTab","timeline");int index=0;foreach(var e in C.timeline.OrderBy(e=>e.order))Call("SetTimelineEvent",e.id,index++);Call("CheckTimeline");return (bool)G.GetType().GetProperty("timelineCorrect",F).GetValue(G);}
 public static void Report(){Call("SetTab","publish");foreach(var claim in C.claims.Where(c=>c.truth=="true"&&c.proof.Any(Held.Contains))){Call("ToggleClaim",claim.id);Field("proofPicker",claim.id);Call("PickProof",claim.proof.First(Held.Contains));}}
 public static string Publish(){Call("Publish","report");return (string)G.GetType().GetProperty("ending",F).GetValue(G);}
 public static string Incomplete(){Call("ResetGame");Call("StartGame");Call("StartGame");Call("Publish","delay");return (string)G.GetType().GetProperty("ending",F).GetValue(G);}
 public static async Task<string> Performance(){Overall();var samples=new System.Collections.Generic.List<float>();int start=Time.frameCount;var watch=System.Diagnostics.Stopwatch.StartNew();while(watch.ElapsedMilliseconds<5000){await Task.Delay(20);samples.Add(Time.unscaledDeltaTime*1000);}samples.Sort();return "frames="+(Time.frameCount-start)+", seconds="+watch.Elapsed.TotalSeconds+", fps="+((Time.frameCount-start)/watch.Elapsed.TotalSeconds)+", sampledP95ms="+samples[(int)(samples.Count*.95)]+", resolution="+Screen.width+"x"+Screen.height;}
 public static string VerifyCases(){var output="";foreach(var id in new[]{"c1","c2","c3","c4"}){Call("LoadCase",id);Call("StartGame");Call("StartGame");var board=UnityEngine.Object.FindFirstObjectByType<Uncut.UncutPhysicalEvidenceBoard>();board.Sync(C,Held,Array.Empty<string[]>());if(board.CardCount!=Held.Distinct().Count())throw new Exception(id+" leaked or duplicated cards");board.Sync(C,Held.Concat(Held),Array.Empty<string[]>());if(board.CardCount!=Held.Distinct().Count())throw new Exception(id+" duplicate cards");output+=id+": board/intro PASS; ";}return output;}
}

