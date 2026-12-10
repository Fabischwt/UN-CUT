using UnityEngine;
using UnityEngine.InputSystem;
namespace Uncut
{
 [RequireComponent(typeof(CharacterController))]
 public sealed class UncutFirstPerson : MonoBehaviour
 {
  public float speed=2.2f, sensitivity=.085f;
  CharacterController body;
  UncutGame game;
  float yaw,pitch;
  bool released;
  Vector3 returnPosition, focusPosition; Quaternion returnRotation, focusRotation; bool focusing, focused;
  public void Focus(Transform station) { if(station==null)return; if(!focused){returnPosition=transform.position;returnRotation=transform.rotation;} focused=true;var direction=(station.position-transform.position).normalized; focusPosition=station.position-direction*1.1f;focusPosition.y=Mathf.Max(1.25f,station.position.y+.25f);if(station.GetComponent<UncutPhysicalEvidenceBoard>()!=null){focusPosition=station.position+new Vector3(.35f,0,-2.1f);}focusRotation=Quaternion.LookRotation(station.position+(station.GetComponent<UncutPhysicalEvidenceBoard>()!=null?Vector3.right*.35f:Vector3.zero)-focusPosition);focusing=true; }
  public void Leave() { if(!focused)return;focused=false;focusPosition=returnPosition;focusRotation=returnRotation;focusing=true;released=false; }
  internal void ResumeLook() => released = false;
  void Awake() { body=GetComponent<CharacterController>(); game=FindFirstObjectByType<UncutGame>(); yaw=transform.eulerAngles.y; pitch=0; }
  public bool CanMove => game!=null && game.ExplorationAvailable && !released && !focusing;
  void Update()
  {
   if(focusing){transform.position=Vector3.Lerp(transform.position,focusPosition,1-Mathf.Exp(-12*Time.unscaledDeltaTime));transform.rotation=Quaternion.Slerp(transform.rotation,focusRotation,1-Mathf.Exp(-12*Time.unscaledDeltaTime));if(Vector3.Distance(transform.position,focusPosition)<.01f){transform.SetPositionAndRotation(focusPosition,focusRotation);focusing=false;yaw=transform.eulerAngles.y;pitch=Mathf.DeltaAngle(0,transform.eulerAngles.x);}}
   bool available=game!=null && game.ExplorationAvailable;
   if(available && !focusing && Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame) released=true;
   Cursor.lockState=CanMove?CursorLockMode.Locked:CursorLockMode.None; Cursor.visible=!CanMove;
   if(!CanMove) return;
   var mouse=Mouse.current; var kb=Keyboard.current;
   if(mouse!=null) { var d=mouse.delta.ReadValue()*sensitivity; yaw+=d.x; pitch=Mathf.Clamp(pitch-d.y,-70,70); transform.rotation=Quaternion.Euler(pitch,yaw,0); }
   if(kb==null) return;
   var input=new Vector2((kb.dKey.isPressed?1:0)-(kb.aKey.isPressed?1:0),(kb.wKey.isPressed?1:0)-(kb.sKey.isPressed?1:0)); input=Vector2.ClampMagnitude(input,1);
   var rotation=Quaternion.Euler(0,yaw,0);
   body.Move((rotation*new Vector3(input.x,0,input.y)*speed+Vector3.down*2)*Time.unscaledDeltaTime);
   var pos=transform.position; pos.x=Mathf.Clamp(pos.x,-3.6f,3.6f); pos.z=Mathf.Clamp(pos.z,-1.7f,5.15f); pos.y=1.65f; transform.position=pos;
  }
  void OnDisable(){ Cursor.lockState=CursorLockMode.None; Cursor.visible=true; }
 }
}




