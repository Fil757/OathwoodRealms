using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public sealed class BattlefieldPreviewWindow : EditorWindow
{
    static BattlefieldPreviewWindow()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) Clear(false);
        };
        AssemblyReloadEvents.beforeAssemblyReload += () => Clear(false);
    }

    [MenuItem("Tools/Oathwood/Battlefield Preview")]
    public static void Open() => GetWindow<BattlefieldPreviewWindow>("Battlefield Preview");

    private void OnGUI()
    {
        EditorGUILayout.HelpBox("Sechs reine Darstellungsmodelle auf den vorhandenen Figurenplätzen. Im Scene View frei verschiebbar. Nicht gespeichert; vor Play Mode automatisch entfernt.", MessageType.Info);
        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button("Populate Battlefield Preview")) Populate();
            if (GUILayout.Button("Refresh Battlefield Preview")) { Clear(true); Populate(); }
            if (GUILayout.Button("Clear Battlefield Preview")) Clear(true);
        }
    }

    public static void Populate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        foreach (var existing in Resources.FindObjectsOfTypeAll<BattlefieldPreviewRoot>())
            if (existing.gameObject.scene == SceneManager.GetActiveScene()) { Selection.activeGameObject=existing.gameObject; return; }
        var inlay = Object.FindFirstObjectByType<TCG.BoardInlay>();
        var caster = Object.FindFirstObjectByType<TCG.FigureCaster>();
        if (!inlay || !caster) { Debug.LogWarning("Battlefield Preview requires the SampleScene board and FigureCaster."); return; }
        var configuration = new SerializedObject(caster);
        var library = configuration.FindProperty("figureLibraryRoot").objectReferenceValue as Transform;
        if (!library) { Debug.LogWarning("No figure library assigned."); return; }
        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Populate Battlefield Preview");
        var root = new GameObject("Battlefield Preview (editor only)",typeof(BattlefieldPreviewRoot));
        root.tag="EditorOnly";
        root.hideFlags=HideFlags.DontSaveInEditor|HideFlags.DontSaveInBuild;
        SceneManager.MoveGameObjectToScene(root, inlay.gameObject.scene);
        var seats = new SerializedObject(inlay);
        try
        {
            PopulateSide(root.transform,library,seats,"nearFigures","nearSeats",inlay.transform);
            PopulateSide(root.transform,library,seats,"farFigures","farSeats",inlay.transform);
            Undo.RegisterCreatedObjectUndo(root,"Populate Battlefield Preview");
            Selection.activeGameObject=root;
            SceneView.RepaintAll();
        }
        catch { Object.DestroyImmediate(root); throw; }
        finally { Undo.CollapseUndoOperations(group); }
    }

    private static void PopulateSide(Transform owner,Transform library,SerializedObject board,string rankName,string seatName,Transform boardTransform)
    {
        var rank=board.FindProperty(rankName).objectReferenceValue as Transform;
        var seats=board.FindProperty(seatName);
        if(!rank || seats==null) return;
        var row=new GameObject(rank.name+" Preview").transform;
        row.SetParent(owner,false);
        row.SetPositionAndRotation(rank.position,rank.rotation);
        row.localScale=rank.lossyScale;
        string[] ids={"F0008","F0007","F0009"};
        for(int i=0;i<Mathf.Min(3,seats.arraySize);i++)
        {
            var template=library.Find(ids[i]);
            var display=template?template.GetComponent<Display_Figure>():null;
            if(!display || !display.FIGURE || !display.FIGURE.FIGURE_PREFAB || !display.MeshAnchor) continue;
            var map=new Dictionary<Transform,Transform>();
            var copy=CopyVisualTree(template,row,map);
            copy.name=display.FIGURE.FIGURE_NAME+" (preview)";
            copy.localPosition=Vector3.zero;copy.localRotation=Quaternion.identity;copy.localScale=Vector3.one;
            var anchor=map[display.MeshAnchor];
            var art=CopyVisualTree(display.FIGURE.FIGURE_PREFAB.transform,anchor,new Dictionary<Transform,Transform>());
            art.localPosition=Vector3.zero;art.localRotation=Quaternion.identity;art.localScale=Vector3.one;
            var shadow=copy.Find("Model/ContactShadow") as RectTransform;
            Vector3 foot=shadow?shadow.TransformPoint(shadow.rect.center):copy.position;
            Vector3 desired=boardTransform.TransformPoint(seats.GetArrayElementAtIndex(i).FindPropertyRelative("fullRankFoot").vector3Value);
            copy.position+=desired-foot;
        }
        foreach(var part in row.GetComponentsInChildren<Transform>(true))
        {
            part.gameObject.hideFlags=HideFlags.DontSaveInEditor|HideFlags.DontSaveInBuild;
            part.gameObject.tag="EditorOnly";
        }
    }

    // Construct render-only objects; never Instantiate a gameplay prefab or run its Awake/OnEnable.
    private static Transform CopyVisualTree(Transform source,Transform parent,Dictionary<Transform,Transform> map)
    {
        bool rect=source is RectTransform;
        var go=rect?new GameObject(source.name,typeof(RectTransform)):new GameObject(source.name);
        go.layer=source.gameObject.layer;
        var t=go.transform;t.SetParent(parent,false);
        if(rect)
        {
            var a=(RectTransform)source;var b=(RectTransform)t;
            b.anchorMin=a.anchorMin;b.anchorMax=a.anchorMax;b.pivot=a.pivot;b.sizeDelta=a.sizeDelta;
        }
        t.localPosition=source.localPosition;t.localRotation=source.localRotation;t.localScale=source.localScale;
        map.Add(source,t);
        if(source.TryGetComponent<MeshFilter>(out var mesh) && source.TryGetComponent<MeshRenderer>(out var renderer))
        {
            go.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
            var r=go.AddComponent<MeshRenderer>();r.sharedMaterials=renderer.sharedMaterials;
            r.shadowCastingMode=renderer.shadowCastingMode;r.receiveShadows=renderer.receiveShadows;
            r.sortingLayerID=renderer.sortingLayerID;r.sortingOrder=renderer.sortingOrder;r.enabled=renderer.enabled;
        }
        if(source.TryGetComponent<SpriteRenderer>(out var sprite))
        {
            var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite.sprite;r.sharedMaterial=sprite.sharedMaterial;
            r.color=sprite.color;r.flipX=sprite.flipX;r.flipY=sprite.flipY;r.sortingOrder=sprite.sortingOrder;
        }
        foreach(Transform child in source) CopyVisualTree(child,t,map);
        go.SetActive(source.gameObject.activeSelf);
        // Library entries are often inactive templates; their descendants keep their authored visibility.
        if(source.parent && source.parent.name.Contains("Library")) go.SetActive(true);
        return t;
    }

    public static void Clear(bool undo)
    {
        foreach(var marker in Resources.FindObjectsOfTypeAll<BattlefieldPreviewRoot>())
        {
            if(!marker || !marker.gameObject.scene.IsValid()) continue;
            if(undo) Undo.DestroyObjectImmediate(marker.gameObject);
            else Object.DestroyImmediate(marker.gameObject);
        }
        SceneView.RepaintAll();
    }
}
