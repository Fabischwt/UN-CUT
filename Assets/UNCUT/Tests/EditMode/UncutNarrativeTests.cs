using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
namespace Uncut.Tests
{
 public class UncutNarrativeTests
 {
  static Type T(string name) => AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("Uncut."+name)).First(t=>t!=null);
  [Test] public void GlobalSequenceHasFiveValidImagesAndCinematicDuration()
  {
   var text=Resources.Load<TextAsset>("UNCUT/Narrative/global"); Assert.That(text,Is.Not.Null);
   var seq=JsonUtility.FromJson(text.text,T("NarrativeSequence"));
   var shots=(Array)T("NarrativeSequence").GetField("shots").GetValue(seq); Assert.That(shots.Length,Is.EqualTo(5));
   float duration=0; foreach(var shot in shots) { Assert.That(Resources.Load<Texture2D>((string)T("NarrativeShot").GetField("image").GetValue(shot)),Is.Not.Null); duration+=(float)T("NarrativeShot").GetField("duration").GetValue(shot); }
   Assert.That(duration,Is.InRange(30,60));
  }
  [Test] public void SkipCallsCompletionExactlyOnce()
  {
   var type=T("UncutNarrativePlayer"); var player=Activator.CreateInstance(type);
   var seq=JsonUtility.FromJson(Resources.Load<TextAsset>("UNCUT/Narrative/global").text,T("NarrativeSequence")); int calls=0;
   type.GetMethod("Play").Invoke(player,new object[]{new VisualElement(),seq,(Action)(()=>calls++)});
   type.GetMethod("Skip").Invoke(player,null); type.GetMethod("Skip").Invoke(player,null);
   Assert.That(calls,Is.EqualTo(1)); Assert.That(type.GetProperty("Playing").GetValue(player),Is.False);
  }
  [Test] public void CancellationDoesNotInvokeCompletion()
  {
   var type=T("UncutNarrativePlayer"); var player=Activator.CreateInstance(type);
   var seq=JsonUtility.FromJson(Resources.Load<TextAsset>("UNCUT/Narrative/global").text,T("NarrativeSequence")); int calls=0;
   type.GetMethod("Play").Invoke(player,new object[]{new VisualElement(),seq,(Action)(()=>calls++)});
   type.GetMethod("Stop").Invoke(player,new object[]{false}); Assert.That(calls,Is.Zero);
  }
 }
}
