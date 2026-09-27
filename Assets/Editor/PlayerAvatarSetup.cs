using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class PlayerAvatarSetup
{
    static PlayerAvatarSetup() { EditorApplication.delayCall += RepairMissingModel; }

    static void RepairMissingModel()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var settings = Resources.Load<PlayerModelSettings>("PlayerModelSettings");
        if (settings != null && settings.model == null) AssignModel();
    }

    [MenuItem("Tools/FPS/Use Blenderdekinai Player Avatar")]
    public static void AssignModel()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Blenderdekinai_Unity.fbx");
        var settings = Resources.Load<PlayerModelSettings>("PlayerModelSettings");
        if (model == null || settings == null)
        {
            Debug.LogError("Player avatar model or PlayerModelSettings is missing.");
            return;
        }
        Undo.RecordObject(settings, "Assign player avatar");
        settings.model = model;
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        Debug.Log("Blenderdekinai player avatar assigned. Idle, walk, run, jump and local crouch motions are enabled.");
    }
}
