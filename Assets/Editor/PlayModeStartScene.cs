
#if UNITY_EDITOR

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class PlayModeStartScene
{
    static PlayModeStartScene()
    {
        SceneAsset sceneAwal = AssetDatabase.LoadAssetAtPath<SceneAsset>(
            "Assets/Scenes/Safepoint.unity"
        );

        if (sceneAwal != null)
        {
            EditorSceneManager.playModeStartScene = sceneAwal;
            Debug.Log("[PlayModeStartScene] Scene awal: Safepoint");
        }
        else
        {
            Debug.LogError("Scene Safepoint tidak ditemukan!");
        }
    }
}

#endif
