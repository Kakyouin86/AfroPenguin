using UnityEditor;
using UnityEngine;

/// <summary>(2026-12-16 #SOCIAL1) Tools > AfroPenguin Settings: selects the settings asset, and makes it if it is missing.</summary>
static class AfroPenguinSettingsMenu
{
    [MenuItem("Tools/AfroPenguin Settings", false, 60)]
    static void Select()
    {
        string path = "Assets/Resources/" + AfroPenguinSettings.ResourcesName + ".asset";
        AfroPenguinSettings asset = AssetDatabase.LoadAssetAtPath<AfroPenguinSettings>(path);
        if (asset == null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            asset = ScriptableObject.CreateInstance<AfroPenguinSettings>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
        }
        Selection.activeObject = asset;
        EditorGUIUtility.PingObject(asset);
    }
}
