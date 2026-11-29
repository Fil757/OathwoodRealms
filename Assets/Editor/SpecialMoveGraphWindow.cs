using UnityEditor;
using UnityEngine;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

public class SpecialMoveGraphWindow : EditorWindow
{
    [MenuItem("Window/TCG/SpecialMove Graph")]
    public static void Open()
    {
        var wnd = GetWindow<SpecialMoveGraphWindow>("SpecialMove Graph");
        wnd.minSize = new Vector2(900, 600);
    }

    private SpecialMoveGraphView graphView;
    private ObjectField soField;
    private ToolbarButton btnRebuild, btnAutoLayout, btnSaveRects, btnSortByGraph, btnAddStep;
    private SpecialMove current;

    private void OnEnable()
    {
        // Graph
        graphView = new SpecialMoveGraphView(() => current);
        graphView.style.flexGrow = 1f;
        rootVisualElement.Add(graphView);

        // Toolbar
        var tb = new Toolbar();

        soField = new ObjectField("SpecialMove")
        {
            objectType = typeof(SpecialMove),
            allowSceneObjects = false
        };
        soField.RegisterValueChangedCallback(evt =>
        {
            current = evt.newValue as SpecialMove;
            graphView.BuildFrom(current);
        });
        tb.Add(soField);

        btnRebuild    = new ToolbarButton(() => graphView.BuildFrom(current)) { text = "Rebuild" };
        btnAutoLayout = new ToolbarButton(() => graphView.AutoLayout())       { text = "Auto-Layout" };
        btnSaveRects  = new ToolbarButton(() => graphView.SaveNodeRects())    { text = "Save Positions/Sizes" };
        btnSortByGraph= new ToolbarButton(() => graphView.ApplyOrderFromEdges()){ text = "Sort by Graph" };
        btnAddStep    = new ToolbarButton(AddStep)                            { text = "+ Add Step" };

        tb.Add(btnRebuild);
        tb.Add(btnAutoLayout);
        tb.Add(btnSaveRects);
        tb.Add(btnSortByGraph);
        tb.Add(btnAddStep);

        rootVisualElement.Add(tb);

        // Drag&Drop aus Project Window
        graphView.RegisterCallback<DragUpdatedEvent>(e =>
        {
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy; e.StopPropagation();
        });
        graphView.RegisterCallback<DragPerformEvent>(e =>
        {
            DragAndDrop.AcceptDrag();
            foreach (var o in DragAndDrop.objectReferences)
            {
                if (o is SpecialMove sm)
                {
                    current = sm;
                    soField.value = sm;
                    graphView.BuildFrom(current);
                    break;
                }
            }
            e.StopPropagation();
        });
    }

    private void AddStep()
    {
        if (current == null) return;

        Undo.RecordObject(current, "Add SpecialMove Step");
        var list = new System.Collections.Generic.List<SpecialMoveStats>(current.Stats ?? new SpecialMoveStats[0]);

        var idx = list.Count;
        var p = new Vector2(100 + 340 * idx, 120);
        var s = new Vector2(560, 560);

        var step = new SpecialMoveStats();
#if UNITY_EDITOR
        step.editor_NodePosition = p;
        step.editor_NodeSize     = s;
#endif
        list.Add(step);

        current.Stats = list.ToArray();
        EditorUtility.SetDirty(current);
        AssetDatabase.SaveAssets();

        graphView.BuildFrom(current);
    }
}
