using System;
using System.Reflection;
using UnityEngine;
public static class NarrativeReview
{
 static object Game => UnityEngine.Object.FindFirstObjectByType<Uncut.UncutGame>();
 static object Call(string name, params object[] args) => Game.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(Game,args);
 public static void Title() { Call("PlayGlobalNarrative"); var n=Game.GetType().GetField("narrative",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(Game); n.GetType().GetField("index",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(n,2); n.GetType().GetMethod("ShowShot",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(n,null); }
 public static void ExportCases() { foreach(var id in new[]{"c1","c2","c3","c4"}) { Call("LoadCase",id); var seq=Call("CaseNarrative"); System.IO.File.WriteAllText(System.IO.Path.Combine(Application.dataPath,"UNCUT/Resources/UNCUT/Narrative/case-"+id+".json"),JsonUtility.ToJson(seq,true)); } }
 public static string VerifyCases()
 {
  var results=new System.Collections.Generic.List<string>();
  var flags=BindingFlags.Instance|BindingFlags.NonPublic;
  foreach(var id in new[]{"c1","c2","c3","c4"}) {
   Call("LoadCase",id);
   var minutes=Game.GetType().GetProperty("minutes",flags).GetValue(Game);
   var actions=Game.GetType().GetProperty("actions",flags).GetValue(Game);
   Call("StartGame");
   var n=Game.GetType().GetField("narrative",flags).GetValue(Game);
   if(!(bool)n.GetType().GetProperty("Playing").GetValue(n)) throw new Exception(id+" intro not playing");
   Skip();
   if(!Equals(minutes,Game.GetType().GetProperty("minutes",flags).GetValue(Game)) || !Equals(actions,Game.GetType().GetProperty("actions",flags).GetValue(Game))) throw new Exception(id+" skip changed budget");
   Call("NarrativeEvent","act-2"); Call("NarrativeEvent","act-2");
   var events=(System.Collections.Generic.HashSet<string>)Game.GetType().GetField("narrativeEvents",flags).GetValue(Game);
   if(events.Count!=1) throw new Exception(id+" duplicate event");
   results.Add(id+": intro/skip/budget/dedup PASS");
  }
  return string.Join("; ",results);
 }
 public static void Replay() => Call("PlayGlobalNarrative");
 public static void Skip() { var n=Game.GetType().GetField("narrative",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(Game); n.GetType().GetMethod("Skip").Invoke(n,null); }
 public static void Case() { Skip(); Call("StartGame"); }
 public static void Office() { Skip(); Call("BeginInvestigation"); }
 public static void Milestone() { Office(); Call("AdvanceAct",2,0); }
 public static void Ending() { Office(); Call("Publish","delay"); }
}



