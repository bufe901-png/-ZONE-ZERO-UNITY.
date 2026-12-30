#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;

public static class ZoneZeroSceneCreator {
    [MenuItem("Tools/Zone Zero/Create Demo Scene")]
    public static void Create() {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        new GameObject("ZoneZeroBootstrap").AddComponent<ZoneZeroGame>();
        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene,"Assets/Scenes/ZoneZero.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("Zone Zero demo scene created.");
    }
}
#endif
