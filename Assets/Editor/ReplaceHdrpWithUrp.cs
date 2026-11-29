#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class ReplaceHdrpWithUrp
{
    [MenuItem("Tools/URP/Replace WorldMatURPFree → URP/Lit")]
    public static void Replace()
    {
        var urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null) { Debug.LogError("URP/Lit nicht gefunden."); return; }

        int count = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material"))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var mat  = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null && mat.shader != null && mat.shader.name.Contains("WorldMatURPFree"))
            {
                mat.shader = urpLit;
                EditorUtility.SetDirty(mat);
                count++;
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"Ersetzt: {count} Material(ien).");
    }
}
#endif

