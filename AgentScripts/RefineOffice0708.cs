using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RefineOffice0708
{
    public static void Apply()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "Scene1" || scene.isDirty)
            throw new System.InvalidOperationException("Open a saved Scene1 before applying the office refinements.");

        var board = Object.FindFirstObjectByType<Uncut.UncutPhysicalEvidenceBoard>();
        var hotspot = board.GetComponent<BoxCollider>();
        Undo.RecordObject(hotspot, "Align board collider with cork");
        hotspot.center = new Vector3(hotspot.center.x, hotspot.center.y, -.045f);
        hotspot.size = new Vector3(hotspot.size.x, hotspot.size.y, .16f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(hotspot);

        var wall = GameObject.Find("BackWallRight").transform;
        Undo.RecordObject(wall, "Close wall beside window");
        float rightEdge = wall.position.x + wall.localScale.x * .5f;
        const float windowEdge = -1.70f;
        wall.position = new Vector3((rightEdge + windowEdge) * .5f, wall.position.y, wall.position.z);
        wall.localScale = new Vector3(rightEdge - windowEdge, wall.localScale.y, wall.localScale.z);
        PrefabUtility.RecordPrefabInstancePropertyModifications(wall);

        // A broad fill closer to the work surfaces avoids the blue hotspot on the ceiling.
        var fill = GameObject.Find("ENV_Light_CoolRoomFill").GetComponent<Light>();
        Undo.RecordObjects(new Object[] { fill, fill.transform }, "Balance room fill");
        fill.transform.position = new Vector3(.3f, 1.95f, 2.45f);
        fill.intensity = 4.7f;
        fill.color = new Color(.80f, .87f, 1f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(fill);
        PrefabUtility.RecordPrefabInstancePropertyModifications(fill.transform);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
