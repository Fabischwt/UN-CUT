using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
namespace Uncut
{
 public partial class UncutGame
 {
  public bool PhysicalBoardFocused => currentScreen=="game" && atStation && tab=="board" && !dialogOpen && !phoneOpen && !titleCardOpen && !narrative.Playing;
  public void SelectPhysicalEvidence(string id){if(!PhysicalBoardFocused||!evidence.Contains(id))return;SelectEvidence(id);environment.GetStationTarget("board").GetComponent<UncutPhysicalEvidenceBoard>()?.SetSelected(selectedEvidence);}
  void RenderPhysicalBoardView()
  {
   stationPanel.AddToClassList("physical-board-view");stationPanel.pickingMode=PickingMode.Ignore;workspace.pickingMode=PickingMode.Ignore;
   var header=Div(workspace,"physical-board-heading blocks-world-input");Txt(header,"ERMITTLUNGSWAND", "f-mono");Txt(header,"Eine Karte ansehen · zweite Karte verknüpfen", "f-semi");
   var detail=Div(workspace,"physical-board-detail blocks-world-input");detail.pickingMode=PickingMode.Position;
   string id=selectedEvidence.FirstOrDefault();
   if(id!=null){var ev=Ev(id);Txt(detail,ev.title,"f-semi");Txt(detail,ev.description,"physical-description");Txt(detail,"HYPOTHESE · Wähle eine zweite Karte.","f-mono");Btn(detail,"Auswahl aufheben",()=>{selectedEvidence.Clear();RenderTab();environment.GetStationTarget("board").GetComponent<UncutPhysicalEvidenceBoard>()?.SetSelected(selectedEvidence);},"btn outline");}
   else {Txt(detail,$"{evidence.Count} Belege · {connections.Count} gesicherte Verbindungen","f-semi");Txt(detail,"Nur entdeckte Belege erscheinen an der Wand. Die roten Fäden zeigen bereits geprüfte Zusammenhänge.","physical-description");}
   if(hasLastConnection){Txt(detail,lastSupported?"✓ Zusammenhang gesichert":"Hypothese nicht gestützt",lastSupported?"accent":"muted");Txt(detail,lastConnectionText,"physical-description");}
   if(connections.Count>0){var list=new ScrollView();list.style.maxHeight=200;detail.Add(list);foreach(var pair in connections){Txt(list,Ev(pair[0]).title+" ↔ "+Ev(pair[1]).title,"physical-connection");}}
  }
 }
}
