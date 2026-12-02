using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

// Shared by the asset Inspector and the graph. Each step exposes only the fields that it executes.
[CustomPropertyDrawer(typeof(SpecialMoveStats))]
internal sealed class SpecialMoveStepDrawer : PropertyDrawer
{
    private static IEnumerable<SerializedProperty> Fields(SerializedProperty step)
    {
        bool sequence = step.FindPropertyRelative(nameof(SpecialMoveStats.kind)).intValue == (int)SpecialMoveStepKind.MoveSequence;
        using var field = step.Copy();
        using var end = step.GetEndProperty();
        for (bool child = field.NextVisible(true); child && !SerializedProperty.EqualContents(field, end); child = field.NextVisible(false))
        {
            bool visible = sequence
                ? field.name is nameof(SpecialMoveStats.kind) or nameof(SpecialMoveStats.description)
                    or nameof(SpecialMoveStats.moves) or nameof(SpecialMoveStats.TIME_GAP_TO_NEXT)
                : field.name != nameof(SpecialMoveStats.moves);
            if (visible) yield return field;
        }
    }

    public override float GetPropertyHeight(SerializedProperty step, GUIContent label)
    {
        float height = EditorGUIUtility.singleLineHeight;
        if (step.isExpanded)
            foreach (var field in Fields(step))
                height += Mathf.Max(0, EditorGUIUtility.standardVerticalSpacing + EditorGUI.GetPropertyHeight(field, true));
        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty step, GUIContent label)
    {
        using var scope = new EditorGUI.PropertyScope(position, label, step);
        var row = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
        step.isExpanded = EditorGUI.Foldout(row, step.isExpanded, scope.content, true);
        if (!step.isExpanded) return;
        using var indent = new EditorGUI.IndentLevelScope();
        foreach (var field in Fields(step))
        {
            float height = EditorGUI.GetPropertyHeight(field, true);
            if (height < 0) continue;
            row.y = row.yMax + EditorGUIUtility.standardVerticalSpacing;
            row.height = height;
            EditorGUI.PropertyField(row, field, true);
        }
    }
}

public class SpecialMoveGraphView : GraphView
{
    private readonly Func<SpecialMove> _getSM;

    public SpecialMoveGraphView(Func<SpecialMove> getSM)
    {
        _getSM = getSM;
        style.flexGrow = 1f;

        // Interaktionen
        this.AddManipulator(new ContentZoomer());
        this.AddManipulator(new ContentDragger());
        this.AddManipulator(new SelectionDragger());
        this.AddManipulator(new RectangleSelector());

        // Grid-Hintergrund
        var grid = new GridBackground();
        Insert(0, grid);
        grid.StretchToParentSize();

        SetupZoom(0.05f, 2f);
    }

    // ---------- Build ----------
    public void BuildFrom(SpecialMove sm)
    {
        DeleteElements(graphElements.ToList());
        if (sm == null) return;

        var nodes = new List<StatsNode>();
        for (int i = 0; i < (sm.Stats?.Length ?? 0); i++)
        {
            var n = new StatsNode(sm, i);
            AddElement(n);
            nodes.Add(n);
        }

        // Standardmäßig linear verbinden
        for (int i = 0; i < nodes.Count - 1; i++)
        {
            var e = nodes[i].output.ConnectTo(nodes[i + 1].input);
            AddElement(e);
        }

        if (nodes.Count > 0) FrameAll();
    }

    // ---------- Auto-Layout (breit) ----------
    public void AutoLayout()
    {
        var sm = _getSM();
        if (sm == null) return;

        const float xStart = 100f, y = 100f, stepX = 620f; // Abstand für breite Nodes
        var nodes = this.nodes.OfType<StatsNode>().OrderBy(n => n.Index).ToList();
        for (int i = 0; i < nodes.Count; i++)
            nodes[i].SetPosition(new Rect(xStart + i * stepX, y, 560, 560));
    }

    // ---------- Persistenz ----------
    public void SaveNodeRects()
    {
        var sm = _getSM();
        if (sm == null) return;

        Undo.RecordObject(sm, "Save Node Rects");
        foreach (var n in this.nodes.OfType<StatsNode>())
        {
#if UNITY_EDITOR
            var r = n.GetPosition();
            sm.Stats[n.Index].editor_NodePosition = r.position;
            sm.Stats[n.Index].editor_NodeSize     = r.size;
#endif
        }
        EditorUtility.SetDirty(sm);
        AssetDatabase.SaveAssets();
    }

    // ---------- Reihenfolge anhand der Kanten ----------
    public void ApplyOrderFromEdges()
    {
        var sm = _getSM();
        if (sm == null || sm.Stats == null || sm.Stats.Length <= 1) return;

        var graphNodes = this.nodes.OfType<StatsNode>().ToList();
        if (graphNodes.Count <= 1) return;

        var incoming = graphNodes.ToDictionary(n => n, n => n.input.connections?.Count() ?? 0);
        var start = graphNodes.FirstOrDefault(n => incoming[n] == 0)
                 ?? graphNodes.OrderBy(n => n.GetPosition().x).First();

        var order = new List<StatsNode>();
        var visited = new HashSet<StatsNode>();
        var cur = start;
        while (cur != null && !visited.Contains(cur))
        {
            order.Add(cur);
            visited.Add(cur);
            var next = cur.output.connections?
                              .Select(c => c.input.node as StatsNode)
                              .FirstOrDefault();
            cur = next;
        }

        if (order.Count != graphNodes.Count)
        {
            // Fallback: sortiere nach X-Position
            order = graphNodes.OrderBy(n => n.GetPosition().x).ToList();
        }

        Undo.RecordObject(sm, "Reorder Stats by Graph");
        var old = sm.Stats.ToArray();
        var newArr = new SpecialMoveStats[old.Length];
        for (int i = 0; i < order.Count; i++)
            newArr[i] = old[order[i].Index];

        sm.Stats = newArr;
        EditorUtility.SetDirty(sm);
        AssetDatabase.SaveAssets();

        BuildFrom(sm); // neu aufbauen für frische Indizes
    }

    // ========== Node ==========
    public class StatsNode : Node
    {
        public int Index { get; private set; }
        public Port input, output;

        private readonly SpecialMove _sm;
        private readonly SerializedObject _soSM;
        private readonly SerializedProperty _propStatsElem;

        public StatsNode(SpecialMove sm, int index)
        {
            _sm = sm;
            Index = index;

            title = $"Step {index + 1}";
            capabilities |= Capabilities.Movable | Capabilities.Selectable | Capabilities.Deletable | Capabilities.Resizable;

            // Kompakter Header / Abstände -> verhindert Leerfläche oben
            titleContainer.style.minHeight = 20;
            titleContainer.style.height = 20;
            titleContainer.style.paddingTop = 0;
            titleContainer.style.paddingBottom = 0;
            titleContainer.style.marginTop = 0;
            titleContainer.style.marginBottom = 2;

            titleButtonContainer.style.display = DisplayStyle.None;

            inputContainer.style.marginTop = 2;
            inputContainer.style.marginBottom = 2;
            outputContainer.style.marginTop = 2;
            outputContainer.style.marginBottom = 2;

            mainContainer.style.paddingTop = 0;
            mainContainer.style.marginTop = 0;

            // Serialized Zugriff
            _soSM = new SerializedObject(_sm);
            var propStats = _soSM.FindProperty("Stats");
            _propStatsElem = propStats.GetArrayElementAtIndex(index);
            var moves = _propStatsElem.FindPropertyRelative(nameof(SpecialMoveStats.moves));
            if (sm.Stats[index].IsSequence()) _propStatsElem.isExpanded = moves.isExpanded = true;

            // ---------- Ports zuerst anlegen (wichtig für sichtbare Linien) ----------
            input = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Single, typeof(float));
            input.portName = "In";
            inputContainer.Add(input);

            output = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
            output.portName = "Out";
            outputContainer.Add(output);

            // Ports nicht „verschwinden“ lassen
            inputContainer.style.minHeight = 20;
            outputContainer.style.minHeight = 20;
            inputContainer.style.paddingLeft = 4;
            outputContainer.style.paddingRight = 4;

            // Optional: Farbe der Ports, falls Theme sehr dunkel ist
            // input.portColor = Color.cyan;
            // output.portColor = Color.cyan;

            // ---------- Voller Inspector im ScrollView ----------
            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.style.flexGrow = 1f;
            scroll.style.marginTop = 0;
            scroll.style.paddingTop = 0;

            var fullIMGUI = new IMGUIContainer(() =>
            {
                _soSM.Update();
                EditorGUI.BeginChangeCheck();
                title = _sm.Stats[Index].IsSequence() ? $"Step {Index + 1} · Move Sequence" : $"Step {Index + 1}";
                EditorGUILayout.PropertyField(_propStatsElem, GUIContent.none, true);
                if (EditorGUI.EndChangeCheck())
                {
                    _soSM.ApplyModifiedProperties();
                    EditorUtility.SetDirty(_sm);
                }
                else
                {
                    _soSM.ApplyModifiedProperties();
                }
            });
            scroll.Add(fullIMGUI);

            // Inhalt in extensionContainer -> keine Luft oben
            extensionContainer.Clear();
            extensionContainer.style.marginTop = 0;
            extensionContainer.style.paddingTop = 0;
            extensionContainer.Add(scroll);

            // Node aufklappen NACHDEM Ports existieren (damit Linien sicher registriert sind)
            expanded = true;
            RefreshExpandedState();

            // Default-Rect (breit) oder gespeicherte Werte
            Vector2 pos = new Vector2(100 + 340 * index, 120);
            Vector2 size = new Vector2(560, 560);

#if UNITY_EDITOR
            if (sm.Stats[index].editor_NodePosition != default) pos = sm.Stats[index].editor_NodePosition;
            if (sm.Stats[index].editor_NodeSize     != default) size = sm.Stats[index].editor_NodeSize;
#endif
            style.minWidth = 520; // Mindestbreite für gute Lesbarkeit
            SetPosition(new Rect(pos, size));

            // Kontext: Delete Step
            this.AddManipulator(new ContextualMenuManipulator(evt =>
            {
                if (!_sm.Stats[Index].IsSequence() && _sm.Stats[Index].SpecialAnimations?.Length > 0)
                    evt.menu.AppendAction("Save animations as preset…", _ => ModularMoveEditor.CreateAnimationPreset(_sm, Index));
                evt.menu.AppendAction("Delete Step", _ =>
                {
                    Undo.RecordObject(_sm, "Delete SpecialMove Step");
                    var list = _sm.Stats.ToList();
                    list.RemoveAt(Index);
                    _sm.Stats = list.ToArray();
                    EditorUtility.SetDirty(_sm);
                    AssetDatabase.SaveAssets();

                    this.GetFirstAncestorOfType<SpecialMoveGraphView>()?.BuildFrom(_sm);
                });
            }));
        }
    }
}
