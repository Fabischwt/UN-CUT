#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class BuildUncutScene
{
    static BuildUncutScene()
    {
        EditorApplication.delayCall += BuildIfMissing;
    }

    [MenuItem("Tools/UNCUT/Build Scene2")]
    private static void BuildIfMissing()
    {
        Scene scene = EditorSceneManager.GetSceneByPath("Assets/Scene2.unity");
        if (!scene.isLoaded)
            return;

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
            if (roots[i].name == "UNCUT Application")
                return;

        GameObject root = new GameObject("UNCUT Application");
        SceneManager.MoveGameObjectToScene(root, scene);
        UncutGame game = root.AddComponent<UncutGame>();
        game.BuildSceneUI();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            Debug.LogError("UNCUT: Scene2 could not be saved.");
    }
}
#endif
