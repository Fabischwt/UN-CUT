using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class PublicationCorner
{
 public static void Apply(){
  var source=GameObject.Find("ENV_Desk_Main");var desk=GameObject.Find("ENV_Desk_Publication");if(desk==null){desk=Object.Instantiate(source,source.transform.parent);desk.name="ENV_Desk_Publication";Undo.RegisterCreatedObjectUndo(desk,"Separate publication workstation");}
  desk.transform.SetPositionAndRotation(new Vector3(2.65f,0,3.55f),Quaternion.Euler(0,90,0));
  var writer=GameObject.Find("ENV_Typewriter_Placeholder");Undo.RecordObject(writer.transform,"Place publication workstation");writer.transform.SetPositionAndRotation(new Vector3(2.65f,.82f,3.55f),Quaternion.Euler(0,90,0));
  var cabinet=GameObject.Find("ENV_FileCabinet_Prop");cabinet.transform.position=new Vector3(-3.25f,0,3.65f);
  GameObject.Find("ENV_Plant_Placeholder").transform.position=new Vector3(-3.2f,0,4.8f);
  EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
 }
}
