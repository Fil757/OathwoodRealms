using UnityEditor;
using UnityEngine;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

public class SpecialMoveGraphWindow : EditorWindow
{
    private const string PresetFolder = "Assets/ScriptableObjects/Modular Special Moves/Presets";

    [MenuItem("Window/TCG/SpecialMove Graph")]
    public static void Open()
    {
        var wnd = GetWindow<SpecialMoveGraphWindow>("SpecialMove Graph");
        wnd.minSize = new Vector2(900, 600);
    }

    private SpecialMoveGraphView graphView;
    private ObjectField soField;
    private ToolbarButton btnRebuild, btnAutoLayout, btnSaveRects, btnSortByGraph, btnAddStep;
    [SerializeField] private SpecialMove current;
    private ModularMoveEditor modularEditor;
    private Toolbar graphTools;
    private EnumField mode;
    private ToolbarToggle gameplay;
    private SpecialMoveMode displayedMode;

    private void OnEnable()
    {
        rootVisualElement.Clear();
        graphView = new SpecialMoveGraphView(() => current);
        graphView.style.flexGrow = 1f;

        // Toolbar
        var tb = new Toolbar();

        soField = new ObjectField("SpecialMove")
        {
            objectType = typeof(SpecialMove),
            allowSceneObjects = false
        };
        soField.RegisterValueChangedCallback(evt => SelectMove(evt.newValue as SpecialMove));
        tb.Add(soField);
        mode = new EnumField(SpecialMoveMode.Custom);
        mode.RegisterValueChangedCallback(evt =>
        {
            if (!current) return;
            Undo.RecordObject(current, "Change Special Move Mode");
            current.mode = (SpecialMoveMode)evt.newValue;
            EditorUtility.SetDirty(current);
            SelectMove(current);
        });
        tb.Add(mode);
        tb.Add(new ToolbarButton(() => SaveCopy(null, false)) { text = "New Modular…" });
        tb.Add(new ToolbarButton(ChoosePreset) { text = "New from Preset…" });
        tb.Add(new ToolbarButton(() => { if (current) SaveCopy(current, true); }) { text = "Save as Preset…" });
        gameplay = new ToolbarToggle { text = "Gameplay / Custom Steps" };
        gameplay.RegisterValueChangedCallback(_ => ShowPage());
        tb.Add(gameplay);
        rootVisualElement.Add(tb);

        graphTools = new Toolbar();
        btnRebuild    = new ToolbarButton(() => graphView.BuildFrom(current)) { text = "Rebuild" };
        btnAutoLayout = new ToolbarButton(() => graphView.AutoLayout())       { text = "Auto-Layout" };
        btnSaveRects  = new ToolbarButton(() => graphView.SaveNodeRects())    { text = "Save Positions/Sizes" };
        btnSortByGraph= new ToolbarButton(() => graphView.ApplyOrderFromEdges()){ text = "Sort by Graph" };
        btnAddStep    = new ToolbarButton(() => AddStep(SpecialMoveStepKind.Effects)) { text = "+ Add Step" };

        graphTools.Add(btnRebuild);
        graphTools.Add(btnAutoLayout);
        graphTools.Add(btnSaveRects);
        graphTools.Add(btnSortByGraph);
        graphTools.Add(btnAddStep);
        graphTools.Add(new ToolbarButton(() => AddStep(SpecialMoveStepKind.MoveSequence)) { text = "+ Move Sequence" });
        rootVisualElement.Add(graphTools);
        rootVisualElement.Add(graphView);
        modularEditor = new ModularMoveEditor();
        rootVisualElement.Add(modularEditor);
        SelectMove(current ? current : Selection.activeObject as SpecialMove);
        Undo.undoRedoPerformed += OnUndo;

        // Drag&Drop aus Project Window
        graphView.RegisterCallback<DragUpdatedEvent>(e =>
        {
            if (InStep(e.target)) return;
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy; e.StopPropagation();
        });
        graphView.RegisterCallback<DragPerformEvent>(e =>
        {
            if (InStep(e.target)) return;
            DragAndDrop.AcceptDrag();
            foreach (var o in DragAndDrop.objectReferences)
            {
                if (o is SpecialMove sm)
                {
                    SelectMove(sm);
                    break;
                }
            }
            e.StopPropagation();
        });
    }

    private static bool InStep(IEventHandler target) => target is VisualElement element &&
        (element is SpecialMoveGraphView.StatsNode || element.GetFirstAncestorOfType<SpecialMoveGraphView.StatsNode>() != null);

    private void OnDisable() => Undo.undoRedoPerformed -= OnUndo;
    private void OnUndo() => SelectMove(current);
    private void OnInspectorUpdate()
    {
        if (current && displayedMode != current.mode) SelectMove(current);
    }

    private void SelectMove(SpecialMove move)
    {
        if (move && displayedMode != move.mode) gameplay.SetValueWithoutNotify(false);
        current = move;
        displayedMode = move ? move.mode : SpecialMoveMode.Custom;
        soField.SetValueWithoutNotify(move);
        mode.SetValueWithoutNotify(displayedMode);
        mode.SetEnabled(move);
        modularEditor.BindMove(move);
        graphView.BuildFrom(move);
        ShowPage();
    }

    private void ShowPage()
    {
        bool modular = current && current.IsModular();
        bool graph = !current || (modular ? gameplay.value : !gameplay.value);
        gameplay.text = modular ? "Gameplay / Custom Steps" : "Figure Intro";
        gameplay.style.display = current ? DisplayStyle.Flex : DisplayStyle.None;
        graphView.style.display = graph ? DisplayStyle.Flex : DisplayStyle.None;
        graphTools.style.display = graph ? DisplayStyle.Flex : DisplayStyle.None;
        modularEditor.style.display = graph ? DisplayStyle.None : DisplayStyle.Flex;
        if (graph) modularEditor.StopPreview();
    }

    [MenuItem("Assets/Create/Specialmove")]
    private static void CreateModularAsset() =>
        ProjectWindowUtil.CreateAsset(NewModular(), "New Specialmove.asset");

    [MenuItem("Assets/Create/TCG/Custom Move Sequence")]
    private static void CreateCustomSequence()
    {
        var move = CreateInstance<SpecialMove>();
        move.mode = SpecialMoveMode.Custom;
        move.SPECIALMOVE_TITLE = "New Move Sequence";
        move.Stats = new[] { NewStep(SpecialMoveStepKind.MoveSequence) };
        ProjectWindowUtil.CreateAsset(move, "New Move Sequence.asset");
    }

    private static SpecialMove NewModular()
    {
        var move = CreateInstance<SpecialMove>();
        move.mode = SpecialMoveMode.Modular;
        move.SPECIALMOVE_TITLE = "New Special Move";
        return move;
    }

    private void ChoosePreset()
    {
        var menu = new GenericMenu();
        if (current)
        {
            menu.AddItem(new GUIContent("Copy selected move"), false, () => SaveCopy(current, false));
            menu.AddSeparator("");
        }
        var paths = System.Array.ConvertAll(AssetDatabase.FindAssets("t:SpecialMove", new[] { PresetFolder }),
            AssetDatabase.GUIDToAssetPath);
        System.Array.Sort(paths, System.StringComparer.OrdinalIgnoreCase);
        foreach (var path in paths)
        {
            var preset = AssetDatabase.LoadAssetAtPath<SpecialMove>(path);
            if (preset) menu.AddItem(new GUIContent(preset.name), false, () => SaveCopy(preset, false));
        }
        menu.ShowAsContext();
    }

    private void SaveCopy(SpecialMove source, bool preset)
    {
        string suggested = source ? source.name + (preset ? " Preset" : " Variant") : "New Modular Move";
        string path = EditorUtility.SaveFilePanelInProject(preset ? "Save complete preset" : "Create special move",
            suggested, "asset", "Choose a new asset name.", preset ? PresetFolder : "Assets/ScriptableObjects");
        if (string.IsNullOrEmpty(path)) return;
        path = AssetDatabase.GenerateUniqueAssetPath(path);
        var move = source ? Instantiate(source) : NewModular();
        if (!preset) move.SPECIALMOVE_ID = System.IO.Path.GetFileNameWithoutExtension(path);
        AssetDatabase.CreateAsset(move, path);
        AssetDatabase.SaveAssetIfDirty(move);
        EditorGUIUtility.PingObject(move);
        if (!preset)
        {
            gameplay.SetValueWithoutNotify(false);
            SelectMove(move);
        }
    }

    private static SpecialMoveStats NewStep(SpecialMoveStepKind kind)
    {
        var step = new SpecialMoveStats { kind = kind };
        if (step.IsSequence()) step.moves = new SpecialMove[1];
        return step;
    }

    private void AddStep(SpecialMoveStepKind kind)
    {
        if (current == null) return;

        Undo.RecordObject(current, "Add SpecialMove Step");
        var list = new System.Collections.Generic.List<SpecialMoveStats>(current.Stats ?? new SpecialMoveStats[0]);

        var idx = list.Count;
        var p = new Vector2(100 + 340 * idx, 120);
        var s = new Vector2(560, 560);

        var step = NewStep(kind);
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
