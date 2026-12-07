using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UIElements;
using Button = UnityEngine.UIElements.Button;

internal sealed class ModularMoveEditor : VisualElement
{
    private const string AnimationFolder = "Assets/ScriptableObjects/Modular Special Moves/Animations";
    private const string ParticleFolder = "Assets/MasterMagicFX";
    private SpecialMove move;
    private SerializedObject asset;
    private SerializedProperty presentation, sequence;
    private ReorderableList cues;
    private readonly VisualElement stage, boardLayer;
    private readonly IVisualElementScheduledItem clock;
    private ModularMoveView previewIntro, previewEffects;
    private ModularWorldPreview previewScene;
    private ModularWorldPlayback worldPlayback;
    private readonly IMGUIContainer worldImage;
    private double started, lastContact;
    private bool details;

    public ModularMoveEditor()
    {
        style.flexGrow = 1;
        style.flexDirection = FlexDirection.Row;
        var scroll = new ScrollView();
        scroll.style.width = Length.Percent(48);
        scroll.style.minWidth = 345;
        scroll.Add(new IMGUIContainer(DrawConfiguration));
        Add(scroll);
        var right = new VisualElement();
        right.style.flexGrow = 1;
        right.style.minWidth = 0;
        Add(right);
        var toolbar = new Toolbar();
        toolbar.Add(new Button(StartPreview) { text = "Play Preview" });
        toolbar.Add(new Button(StopPreview) { text = "Stop" });
        toolbar.Add(new Label("Preview · sample targets"));
        right.Add(toolbar);
        stage = new VisualElement();
        stage.style.overflow = Overflow.Hidden;
        stage.style.backgroundColor = new Color(0.075f, 0.095f, 0.10f);
        stage.RegisterCallback<GeometryChangedEvent>(e =>
        {
            if (e.newRect.width != e.oldRect.width) stage.style.height = e.newRect.width * 9 / 16f;
        });
        right.Add(stage);
        worldImage = new IMGUIContainer(() => previewScene?.Draw(new Rect(Vector2.zero, stage.contentRect.size)));
        worldImage.pickingMode = PickingMode.Ignore;
        worldImage.StretchToParentSize();
        stage.Add(worldImage);
        boardLayer = new VisualElement();
        boardLayer.StretchToParentSize();
        stage.Add(boardLayer);
        clock = schedule.Execute(Tick).Every(16);
        clock.Pause();
        RegisterCallback<DetachFromPanelEvent>(_ => StopPreview());
    }

    public void BindMove(SpecialMove selected)
    {
        StopPreview();
        move = selected;
        asset = move ? new SerializedObject(move) : null;
        boardLayer.Clear();
        if (!move) return;
        presentation = asset.FindProperty(move.IsModular() ? nameof(SpecialMove.presentation) : nameof(SpecialMove.figureIntro));
        if (!move.IsModular())
        {
            DrawBoard();
            return;
        }
        sequence = presentation.FindPropertyRelative(nameof(ModularPresentation.sequence));
        cues = new ReorderableList(asset, sequence, true, true, true, true);
        cues.drawHeaderCallback = rect => EditorGUI.LabelField(rect, "Effect sequence");
        cues.drawElementCallback = (rect, index, active, focused) =>
        {
            if (index >= sequence.arraySize) return;
            var cue = sequence.GetArrayElementAtIndex(index);
            var pattern = cue.FindPropertyRelative("pattern");
            var target = cue.FindPropertyRelative("target");
            float duration = cue.FindPropertyRelative("duration").floatValue;
            var kind = (MoveCueKind)cue.FindPropertyRelative("kind").enumValueIndex;
            if (kind != MoveCueKind.Overlay)
            {
                var source = cue.FindPropertyRelative(kind == MoveCueKind.ParticlePrefab ? "particlePrefab" : "customAnimation");
                string name = source.objectReferenceValue ? source.objectReferenceValue.name : "(choose asset)";
                EditorGUI.LabelField(rect, $"{index + 1}.  {kind}  ·  {name}");
                return;
            }
            EditorGUI.LabelField(rect, $"{index + 1}.  {pattern.enumDisplayNames[pattern.enumValueIndex]}   →   " +
                $"{target.enumDisplayNames[target.enumValueIndex]}     {duration:0.##} s");
        };
        cues.onAddCallback = list =>
        {
            asset.ApplyModifiedProperties();
            Undo.RecordObject(move, "Add presentation cue");
            var items = new List<ModularMoveCue>(move.presentation.sequence ?? Array.Empty<ModularMoveCue>());
            items.Add(new ModularMoveCue());
            move.presentation.sequence = items.ToArray();
            EditorUtility.SetDirty(move);
            asset.Update();
            list.index = items.Count - 1;
        };
        cues.index = sequence.arraySize > 0 ? 0 : -1;
        DrawBoard();
    }

    private void DrawConfiguration()
    {
        if (!move || asset == null) return;
        asset.Update();
        EditorGUILayout.Space(4);
        EditorGUILayout.PropertyField(asset.FindProperty(nameof(SpecialMove.SPECIALMOVE_TITLE)), new GUIContent("Special move name"));
        details = EditorGUILayout.Foldout(details, "Identity, cost and bot condition", true);
        if (details)
        {
            foreach (var name in new[] { "SPECIALMOVE_ID", "SPECIALMOVE_DESCRIPTION", "SPECIALMOVE_LOAD_COST", "MakeSenseEvaluation_Block" })
                EditorGUILayout.PropertyField(asset.FindProperty(name));
        }
        Field("theme", move.IsModular() ? "Default VFX theme" : "Intro theme");
        Field("cinematicIntroduction");
        if (presentation.FindPropertyRelative("cinematicIntroduction").boolValue)
        {
            Field("introDuration");
            Field("flyInSound", "Fly-in sound");
            Field("moveStart", "Move start");
            if (presentation.FindPropertyRelative("moveStart").enumValueIndex == (int)IntroMoveStart.DuringIntro)
                Field("startAtPercent", "Start at (%)");
            else
                Field("delayAfterIntro", "Delay after intro (s)");
            Field("skipWhenLinked");
            Field("cameraEffect");
            Field("cameraPush");
            Field("edgeShade");
            Field("edgeColorStrength");
            Field("focusLight");
            Field("outroDuration");
            Field("showMoveTitle");
        }
        Field("previewFigure", "Preview figure");
        if (move.IsModular()) DrawModularCues();
        if (asset.ApplyModifiedProperties())
        {
            StopPreview();
            DrawBoard();
        }
        if (GUILayout.Button("Save Move")) AssetDatabase.SaveAssetIfDirty(move);
    }

    private void DrawModularCues()
    {
        Field("activationSound");
        Field("impactSound");
        Field("screenShake");
        cues.DoLayoutList();
        if (cues.index >= 0 && cues.index < sequence.arraySize)
        {
            var cue = sequence.GetArrayElementAtIndex(cues.index);
            void Cue(string name) => EditorGUILayout.PropertyField(cue.FindPropertyRelative(name));
            Cue("kind");
            var kind = (MoveCueKind)cue.FindPropertyRelative("kind").enumValueIndex;
            if (kind == MoveCueKind.CustomAnimation) DrawCustomPreset(cue.FindPropertyRelative("customAnimation"));
            else
            {
                if (kind == MoveCueKind.ParticlePrefab)
                {
                    var prop = cue.FindPropertyRelative("particlePrefab");
                    var prefab = (GameObject)EditorGUILayout.ObjectField("Particle prefab", prop.objectReferenceValue,
                        typeof(GameObject), false);
                    prop.objectReferenceValue = prefab;
                    if (GUILayout.Button("Choose MasterMagicFX effect…"))
                        ChooseAsset<GameObject>(prop, ParticleFolder, "t:Prefab", true);
                    if (prefab && !prefab.GetComponentInChildren<ParticleSystem>(true))
                        EditorGUILayout.HelpBox("Choose an effect prefab containing a Particle System.", MessageType.Warning);
                    Cue("particlePath");
                    if (cue.FindPropertyRelative("particlePath").enumValueIndex != (int)ParticlePath.AtTarget)
                        Cue("faceTravel");
                    Cue("prefabScale");
                    Cue("prefabEuler");
                    Cue("prefabOffset");
                }
                else
                {
                    Cue("pattern");
                    var pattern = (MovePattern)cue.FindPropertyRelative("pattern").enumValueIndex;
                    if (pattern == MovePattern.Summon || pattern == MovePattern.Transformation) Cue("apparition");
                    Cue("themeOverride");
                    Cue("overrideColors");
                    if (cue.FindPropertyRelative("overrideColors").boolValue) { Cue("primary"); Cue("secondary"); }
                    Cue("scale");
                    Cue("intensity");
                    Cue("opacity");
                    Cue("particles");
                }
                Cue("target");
                var target = (MoveVisualTarget)cue.FindPropertyRelative("target").enumValueIndex;
                if (target == MoveVisualTarget.OwnFigures || target == MoveVisualTarget.EnemyFigures) Cue("sign");
                Cue("duration");
                Cue("playImpactSound");
            }
            Cue("delay");
            Cue("cueSound");
        }
    }

    private void Field(string name, string label = null)
    {
        var prop = presentation.FindPropertyRelative(name);
        EditorGUILayout.PropertyField(prop, new GUIContent(label ?? prop.displayName, prop.tooltip));
    }

    private void DrawCustomPreset(SerializedProperty property)
    {
        EditorGUILayout.PropertyField(property, new GUIContent("Animation preset"));
        if (GUILayout.Button("Choose animation preset…"))
            ChooseAsset<SpecialMove>(property, AnimationFolder, "t:SpecialMove", false);
        var preset = property.objectReferenceValue as SpecialMove;
        if (preset)
        {
            if (preset.IsModular())
                EditorGUILayout.HelpBox("Select a Custom move. Its SpecialAnimations supply the animation track.", MessageType.Warning);
            if (GUILayout.Button("Inspect animation preset")) Selection.activeObject = preset;
        }
        if (!GUILayout.Button("Create animation preset…")) return;
        var created = CreateAnimationPreset();
        if (created) property.objectReferenceValue = created;
    }

    internal static SpecialMove CreateAnimationPreset(SpecialMove source = null, int stepIndex = 0)
    {
        string suggested = source ? source.name + " Step " + (stepIndex + 1) : "New Animation";
        string path = EditorUtility.SaveFilePanelInProject("Create animation preset", suggested, "asset",
            "Choose a name for the reusable animation.", AnimationFolder);
        if (string.IsNullOrEmpty(path)) return null;
        path = AssetDatabase.GenerateUniqueAssetPath(path);
        var preset = ScriptableObject.CreateInstance<SpecialMove>();
        preset.mode = SpecialMoveMode.Custom;
        preset.SPECIALMOVE_TITLE = System.IO.Path.GetFileNameWithoutExtension(path);
        preset.SPECIALMOVE_ID = preset.SPECIALMOVE_TITLE;
        var step = new SpecialMoveStats { useStats = false };
        if (source)
        {
            // Unity clones serialized animation rows and preserves referenced audio and particle assets.
            var copy = UnityEngine.Object.Instantiate(source);
            step.SpecialAnimations = copy.Stats[stepIndex].SpecialAnimations;
            step.TIME_GAP_TO_NEXT = copy.Stats[stepIndex].TIME_GAP_TO_NEXT;
            UnityEngine.Object.DestroyImmediate(copy);
        }
        else
            step.SpecialAnimations = new[] { new SpecialMoveAnimations { useFigure = true,
                SPECIALMOVE_ANIMATION_TARGETED_PLAYER = TargetedPlayer.Self,
                SPECIALMOVE_ANIMATION_FIGURE_ANIMATION = FigureAnimation.Hover, FIGURE_hoverDistance = -65 } };
        preset.Stats = new[] { step };
        AssetDatabase.CreateAsset(preset, path);
        EditorGUIUtility.PingObject(preset);
        return preset;
    }

    private void ChooseAsset<T>(SerializedProperty property, string folder, string filter, bool particleLibrary)
        where T : UnityEngine.Object
    {
        var menu = new GenericMenu();
        var owner = move;
        string field = property.propertyPath;
        var selected = property.objectReferenceValue;
        var paths = Array.ConvertAll(AssetDatabase.FindAssets(filter, new[] { folder }), AssetDatabase.GUIDToAssetPath);
        Array.Sort(paths, StringComparer.OrdinalIgnoreCase);
        foreach (string path in paths)
        {
            // The pack also contains demo bundles and controller prefabs. List the individual effect prefabs.
            if (particleLibrary && !path.Contains("/Prefabs/Par_")) continue;
            string label = path.Substring(folder.Length + 1);
            label = label.Substring(0, label.LastIndexOf('.')).Replace("/Prefabs/Par_", "/");
            menu.AddItem(new GUIContent(label), selected && AssetDatabase.GetAssetPath(selected) == path, () =>
            {
                if (!owner || owner != move) return;
                var so = new SerializedObject(owner);
                var slot = so.FindProperty(field);
                if (slot == null) return;
                slot.objectReferenceValue = AssetDatabase.LoadAssetAtPath<T>(path);
                so.ApplyModifiedProperties();
                StopPreview();
            });
        }
        menu.ShowAsContext();
    }

    private ModularMoveBoard SampleBoard(ModularWorldPreview scene = null)
    {
        var figure = move.IntroSettings.previewFigure;
        MoveAnchor Anchor(Vector2 screen, bool actor = false, Figure art = null) =>
            scene != null ? scene.Anchor(screen, actor, art) : new MoveAnchor(screen, Vector3.zero);
        var board = new ModularMoveBoard
        {
            ownBase = Anchor(new Vector2(0.12f, 0.77f)), enemyBase = Anchor(new Vector2(0.88f, 0.23f)),
            center = Anchor(new Vector2(0.5f, 0.5f)),
            portrait = figure ? figure.FigurePortraitSprite : null,
            casterName = figure ? figure.FIGURE_NAME : ""
        };
        foreach (var sign in new[] { CardSign.Heart, CardSign.Spade, CardSign.Club })
        {
            float x = 0.22f + (int)sign * 0.14f;
            board.allies.Add((sign, Anchor(new Vector2(x, 0.72f), true, figure && figure.FIGURE_TYPE == sign.ToString() ? figure : null)));
            board.enemies.Add((sign, Anchor(new Vector2(1-x, 0.28f), true)));
        }
        board.caster = board.allies[1].anchor;
        foreach (var ally in board.allies)
            if (figure && figure.FIGURE_TYPE == ally.sign.ToString()) board.caster = ally.anchor;
        board.currentTarget = board.enemies[1].anchor;
        return board;
    }

    private void DrawBoard()
    {
        boardLayer.Clear();
        var board = SampleBoard();
        void Marker(Vector2 point, string text, Color color)
        {
            var mark = new Label(text);
            mark.style.position = Position.Absolute;
            mark.style.left = Length.Percent(point.x * 100);
            mark.style.top = Length.Percent(point.y * 100);
            mark.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
            mark.style.color = color;
            mark.style.fontSize = 13;
            boardLayer.Add(mark);
        }
        var ally = new Color(0.60f, 0.77f, 0.71f);
        var enemy = new Color(0.81f, 0.61f, 0.49f);
        Marker(board.ownBase.screen, "Base", ally);
        Marker(board.enemyBase.screen, "Base", enemy);
        foreach (var figure in board.allies) Marker(figure.anchor.screen, figure.sign.ToString(), ally);
        foreach (var figure in board.enemies) Marker(figure.anchor.screen, figure.sign.ToString(), enemy);
    }

    private void StartPreview()
    {
        if (!move || move.IntroSettings == null) return;
        StopPreview();
        previewScene = new ModularWorldPreview();
        var board = SampleBoard(previewScene);
        previewIntro = new ModularMoveView(move, board, part: ModularMoveView.Part.Intro);
        stage.Add(previewIntro);
        if (move.IsModular())
        {
            previewEffects = new ModularMoveView(move, board, part: ModularMoveView.Part.Effects);
            previewEffects.style.display = DisplayStyle.None;
            worldPlayback = new ModularWorldPlayback(previewEffects.World, previewScene.Root, true);
            boardLayer.Add(previewEffects);
        }
        started = EditorApplication.timeSinceStartup;
        lastContact = double.NegativeInfinity;
        if (move.IntroSettings.cinematicIntroduction)
            previewScene.PlayIntroSound(move.IntroSettings.FlyInProfile);
        clock.Resume();
    }

    private void Tick()
    {
        if (previewIntro == null || !move) { StopPreview(); return; }
        double now = EditorApplication.timeSinceStartup;
        float elapsed = (float)(now - started);
        previewIntro.SetTime(elapsed);
        float effectsTime = elapsed - previewIntro.MoveStartTime;
        if (previewEffects != null && effectsTime >= 0)
        {
            previewEffects.style.display = DisplayStyle.Flex;
            worldPlayback.Advance(effectsTime);
            previewEffects.Advance(effectsTime, _ => lastContact = now);
        }
        worldImage.MarkDirtyRepaint();
        float since = (float)(now - lastContact);
        if (since < 0.16f)
        {
            float magnitude = move.presentation.screenShake * stage.contentRect.width / 1600f * (1-since/0.16f);
            boardLayer.style.translate = new Translate(Mathf.Sin(since*240)*magnitude, Mathf.Sin(since*185)*magnitude);
        }
        else boardLayer.style.translate = Translate.None();
        if (elapsed >= previewIntro.Duration && effectsTime >= (previewEffects?.Duration ?? 0))
            StopPreview();
    }

    public void StopPreview()
    {
        clock.Pause();
        worldPlayback?.Dispose();
        worldPlayback = null;
        previewScene?.Dispose();
        previewScene = null;
        worldImage.MarkDirtyRepaint();
        if (previewIntro?.parent != null) previewIntro.RemoveFromHierarchy();
        if (previewEffects?.parent != null) previewEffects.RemoveFromHierarchy();
        previewIntro = previewEffects = null;
        boardLayer.style.translate = Translate.None();
    }
}
