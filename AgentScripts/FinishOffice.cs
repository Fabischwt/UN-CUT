using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class FinishOffice
{
 public static void Apply()
 {
  var shell=GameObject.Find("ENV_RoomShell_Placeholder");
  var old=GameObject.Find("PLACEHOLDER_WindowSky");if(old!=null)old.GetComponent<Renderer>().enabled=false;
  var go=GameObject.Find("Office City Backdrop");if(go==null){go=new GameObject("Office City Backdrop");Undo.RegisterCreatedObjectUndo(go,"Correct window projection");go.transform.SetParent(shell.transform);go.AddComponent<MeshFilter>();go.AddComponent<MeshRenderer>();}
  go.transform.SetPositionAndRotation(new Vector3(-2.70f,2.12f,5.53f),Quaternion.identity);
  go.transform.localScale=Vector3.one;
  string meshPath="Assets/UNCUT/Environment/Materials/WindowBackdrop.asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
  if(mesh==null){mesh=new Mesh();mesh.name="Window plane upright";AssetDatabase.CreateAsset(mesh,meshPath);}
  mesh.vertices=new[]{new Vector3(-.96f,-.71f,0),new Vector3(.96f,-.71f,0),new Vector3(.96f,.71f,0),new Vector3(-.96f,.71f,0)};
  mesh.uv=new[]{new Vector2(.02f,.24f),new Vector2(.80f,.24f),new Vector2(.80f,.98f),new Vector2(.02f,.98f)};mesh.triangles=new[]{0,2,1,0,3,2};mesh.RecalculateNormals();mesh.RecalculateBounds();go.GetComponent<MeshFilter>().sharedMesh=mesh;
  var material=AssetDatabase.LoadAssetAtPath<Material>("Assets/UNCUT/Environment/Materials/MAT_0708_City.mat");material.shader=Shader.Find("Universal Render Pipeline/Unlit");material.color=Color.white;material.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/UNCUT/Resources/UNCUT/Narrative/city-0708.png");material.mainTextureScale=Vector2.one;material.mainTextureOffset=Vector2.zero;go.GetComponent<Renderer>().sharedMaterial=material;
  var ceiling=GameObject.Find("Ceiling");ceiling.transform.position=new Vector3(0,3.35f,1.8f);
  var key=GameObject.Find("ENV_Light_WarmKey").GetComponent<Light>();key.intensity=1.1f;key.color=new Color(1,.9f,.77f);key.transform.rotation=Quaternion.Euler(55,-25,0);key.shadowStrength=.65f;
  var fill=GameObject.Find("ENV_Light_CoolRoomFill").GetComponent<Light>();fill.color=new Color(.73f,.83f,1);fill.intensity=6;fill.range=10;fill.shadows=LightShadows.None;fill.transform.position=new Vector3(0,2.6f,2.2f);
  var lamp=GameObject.Find("ENV_Light_DeskLampGlow").GetComponent<Light>();lamp.intensity=1.2f;lamp.color=new Color(1,.78f,.5f);lamp.range=3.5f;
  RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.35f,.38f,.43f);
  EditorUtility.SetDirty(mesh);EditorUtility.SetDirty(material);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
 }
}
