using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;

public static class RSSTextRepair
{
    [MenuItem("Roll Spin Solve/Repair Text Materials")]
    public static void Repair()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Exit Play Mode before repairing text."); return; }
        const string root = "Assets/RollSpinSolve/";
        AssetDatabase.ImportAsset(root + "Shaders/DepthText.shader", ImportAssetOptions.ForceUpdate);
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(root + "Shaders/DepthText.shader");
        if (!shader || !shader.isSupported) { Debug.LogError("RSS text shader unavailable. Check the shader Inspector and confirm URP is active."); return; }
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (!font || !font.material) { Debug.LogError("RSS font unavailable."); return; }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(root + "Materials/DepthText.mat");
        if (!mat) { if (!AssetDatabase.IsValidFolder(root + "Materials")) AssetDatabase.CreateFolder(root.TrimEnd('/'), "Materials"); mat = new Material(shader); AssetDatabase.CreateAsset(mat, root + "Materials/DepthText.mat"); }
        Undo.RecordObject(mat, "Repair RSS text material");
        mat.shader = shader;
        mat.mainTexture = font.material.mainTexture;
        mat.renderQueue = -1;
        EditorUtility.SetDirty(mat);
        int count = 0;
        foreach (var label in Object.FindObjectsByType<RSSTextDepth>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var t = label.GetComponent<TextMesh>(); var r = label.GetComponent<MeshRenderer>();
            if (!t || !r) continue;
            Undo.RecordObject(t, "Repair RSS font"); Undo.RecordObject(r, "Repair RSS text renderer");
            t.font = font; r.sharedMaterial = mat;
            EditorUtility.SetDirty(t); EditorUtility.SetDirty(r);
            EditorSceneManager.MarkSceneDirty(label.gameObject.scene);
            count++;
        }
        mat.mainTexture = font.material.mainTexture;
        AssetDatabase.SaveAssets();
        Debug.Log("RSS text repair: updated " + count + " labels. Save the scene and test in Play Mode.");
    }
}
