using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
namespace Uncut.Tests.PlayMode
{
 public class UncutExplorationTests : InputTestFixture
 {
  [UnityTest] public IEnumerator ExplorationMovesWithoutSpendingInvestigationResources()
  {
   yield return SceneManager.LoadSceneAsync("Scene1");yield return null;
   var asm=System.AppDomain.CurrentDomain.GetAssemblies().First(a=>a.GetName().Name=="Assembly-CSharp");var type=asm.GetType("Uncut.UncutGame");
   var game=Object.FindObjectsByType(type,FindObjectsSortMode.None).First();var flags=BindingFlags.Instance|BindingFlags.NonPublic;
   var fps=Camera.main.GetComponent(asm.GetType("Uncut.UncutFirstPerson"));Assert.That(fps,Is.Not.Null);
   Assert.That((bool)fps.GetType().GetProperty("CanMove").GetValue(fps),Is.False,"Cinematic must block movement");
   for(int i=0;i<3;i++)type.GetMethod("StartGame",flags).Invoke(game,null);
   yield return new WaitForSecondsRealtime(5.5f);
   var minutes=type.GetProperty("minutes",flags).GetValue(game);var actions=type.GetProperty("actions",flags).GetValue(game);
   var start=Camera.main.transform.position; var keyboard=InputSystem.AddDevice<Keyboard>();Press(keyboard.wKey);yield return new WaitForSecondsRealtime(.6f);Release(keyboard.wKey);
   Assert.That(Vector3.Distance(start,Camera.main.transform.position),Is.GreaterThan(.1f));
   Assert.That(type.GetProperty("minutes",flags).GetValue(game),Is.EqualTo(minutes));Assert.That(type.GetProperty("actions",flags).GetValue(game),Is.EqualTo(actions));
   var interactionType=asm.GetType("Uncut.UncutInteractable");
   var monitor=Object.FindObjectsByType(interactionType,FindObjectsSortMode.None).Cast<Component>().First(c=>(string)interactionType.GetProperty("StationId").GetValue(c)=="video");
   var target=monitor.GetComponentInChildren<Collider>().bounds.center;
   var wanted=Quaternion.LookRotation(target-Camera.main.transform.position).eulerAngles;
   var mouse=InputSystem.AddDevice<Mouse>();float sensitivity=(float)fps.GetType().GetField("sensitivity").GetValue(fps);
   Set(mouse.delta,new Vector2(Mathf.DeltaAngle(Camera.main.transform.eulerAngles.y,wanted.y)/sensitivity,-Mathf.DeltaAngle(Camera.main.transform.eulerAngles.x,wanted.x)/sensitivity));yield return null;Set(mouse.delta,Vector2.zero);yield return null;
   var prompt = (UnityEngine.UIElements.VisualElement)type.GetField("environmentInteractionPrompt", flags).GetValue(game);
   var action = (UnityEngine.UIElements.Label)type.GetField("environmentInteractionAction", flags).GetValue(game);
   Assert.That(prompt.name, Is.EqualTo("environment-interaction-prompt"));
   Assert.That(prompt.ClassListContains("visible"), Is.True, "Looking at an available station should reveal the contextual prompt");
   Assert.That(action.text, Is.EqualTo("E · ÖFFNEN"));
   Press(keyboard.eKey);yield return null;Release(keyboard.eKey);yield return null;
   Assert.That(type.GetField("atStation",flags).GetValue(game),Is.True,"E at the viewed monitor must open the physical workstation");
   Assert.That((bool)fps.GetType().GetProperty("CanMove").GetValue(fps),Is.False,"Station focus must block movement");
   Assert.That(prompt.ClassListContains("visible"), Is.False, "The interaction prompt should clear when the station opens");
   type.GetMethod("GoDesk",flags).Invoke(game,null);yield return new WaitForSecondsRealtime(.6f);
   Assert.That(Camera.main.transform.position.y,Is.EqualTo(1.65f).Within(.05f));

   Press(keyboard.escapeKey); yield return null;
   Release(keyboard.escapeKey); yield return null;
   Assert.That(UnityEngine.Cursor.lockState, Is.EqualTo(CursorLockMode.None));
   var root = ((Component)game).GetComponent<UIDocument>().rootVisualElement;
   var panelSize = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(Screen.width, Screen.height));
   var budget = root.Q("hud-actions").worldBound.center;
   var budgetPoint = new Vector2(budget.x / panelSize.x * Screen.width, Screen.height - budget.y / panelSize.y * Screen.height);
   Set(mouse.position, budgetPoint); yield return null;
   Press(mouse.leftButton); yield return null;
   Release(mouse.leftButton); yield return null;
   Assert.That(UnityEngine.Cursor.lockState, Is.EqualTo(CursorLockMode.None), "A click on the HUD must leave its pointer available");
   Assert.That(type.GetField("atStation",flags).GetValue(game), Is.False, "The budget display must not open another station");
  }
  [UnityTest] public IEnumerator PhysicalBoardUsesDiscoveredCardsAndRealPointerConnections()
  {
   yield return SceneManager.LoadSceneAsync("Scene1");yield return null;
   var asm=System.AppDomain.CurrentDomain.GetAssemblies().First(a=>a.GetName().Name=="Assembly-CSharp");var type=asm.GetType("Uncut.UncutGame");
   var game=Object.FindObjectsByType(type,FindObjectsSortMode.None).First();var flags=BindingFlags.Instance|BindingFlags.NonPublic;
   object Call(string n,params object[] args)=>type.GetMethod(n,flags).Invoke(game,args);
   for(int i=0;i<3;i++)Call("StartGame");yield return new WaitForSecondsRealtime(5.5f);
   Call("SetTab","video");Call("SeekVideo",2f);type.GetField("markRect",flags).SetValue(game,(Rect?)new Rect(.4f,.45f,.16f,.2f));Call("MarkVideoMoment");
   Call("ConsumeAction","archive");Call("CloseDialog");Call("ConsumeAction","staff");Call("CloseDialog");Call("SetTab","board");yield return new WaitForSecondsRealtime(.8f);
   var boardType=asm.GetType("Uncut.UncutPhysicalEvidenceBoard");var board=Object.FindObjectsByType(boardType,FindObjectsSortMode.None).First();
   var held=(System.Collections.Generic.IReadOnlyList<string>)type.GetProperty("evidence",flags).GetValue(game);
   Assert.That(boardType.GetProperty("CardCount").GetValue(board),Is.EqualTo(held.Distinct().Count()));
   var targets=Object.FindObjectsByType(asm.GetType("Uncut.UncutEvidenceCardTarget"),FindObjectsSortMode.None).Cast<Component>().ToArray();
   Assert.That(targets.All(t=>held.Contains((string)t.GetType().GetField("EvidenceId").GetValue(t))),Is.True,"Hidden evidence must not appear");
   var mouse=InputSystem.AddDevice<Mouse>();
   Assert.That(type.GetProperty("PhysicalBoardFocused").GetValue(game), Is.True);
   foreach(var id in new[]{"viral","memo"}){
    var card=targets.First(t=>(string)t.GetType().GetField("EvidenceId").GetValue(t)==id);
    var point = (Vector2)Camera.main.WorldToScreenPoint(card.transform.position);
    Assert.That(Physics.Raycast(Camera.main.ScreenPointToRay(point), out var hit, 4f, 1 << card.gameObject.layer), Is.True);
    Assert.That(hit.collider.gameObject, Is.SameAs(card.gameObject), "The board frame must not intercept card clicks");
    Set(mouse.position,point);yield return null;
    Press(mouse.leftButton);yield return null;
    if (id == "viral")
      Assert.That((System.Collections.Generic.List<string>)type.GetField("selectedEvidence", flags).GetValue(game), Does.Contain("viral"));
    Release(mouse.leftButton);yield return null;
   }
   var connected=(System.Collections.Generic.IReadOnlyList<string[]>)type.GetProperty("connections",flags).GetValue(game);
   Assert.That(connected.Any(p=>p.Contains("viral")&&p.Contains("memo")),Is.True,"Physical card clicks must call the authoritative evidence rule");
   int count=(int)boardType.GetProperty("CardCount").GetValue(board);Call("RenderHeader");Call("RenderHeader");Assert.That(boardType.GetProperty("CardCount").GetValue(board),Is.EqualTo(count));
   Call("LoadCase","c2");Call("StartGame");Call("StartGame");yield return null;
   var resetHeld=(System.Collections.Generic.IReadOnlyList<string>)type.GetProperty("evidence",flags).GetValue(game);
   Assert.That(boardType.GetProperty("CardCount").GetValue(board),Is.EqualTo(resetHeld.Count));
  } }
}


