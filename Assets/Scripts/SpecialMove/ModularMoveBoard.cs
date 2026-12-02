using System;
using System.Collections.Generic;
using UnityEngine;

// Screen coordinates are captured before resolution. A destroyed actor leaves a world-space hit point.
public sealed class MoveAnchor
{
    public readonly Vector2 screen;
    public readonly Transform figure, model, effect;
    private readonly Vector3 initialWorld, modelInFigure;
    private readonly bool followModelOffset;
    public MoveAnchor(Vector2 screen, Vector3 world, Transform effect = null, Transform figure = null, Transform model = null)
    {
        this.screen = screen;
        initialWorld = world;
        this.effect = effect;
        this.figure = figure;
        this.model = model;
        followModelOffset = model && figure && effect && !effect.IsChildOf(model);
        if (followModelOffset) modelInFigure = figure.InverseTransformPoint(model.position);
    }
    public Vector3 Position => !effect ? initialWorld : effect.position +
        (followModelOffset && model && figure ? model.position - figure.TransformPoint(modelInFigure) : Vector3.zero);
    public Vector3 Offset(Vector3 local) => effect ? effect.TransformVector(local) : local;
}

public sealed class ModularMoveBoard
{
    public MoveAnchor caster, currentTarget, ownBase, enemyBase;
    public Transform pointZero;
    public bool mirrored;
    public Vector3 mirrorEulerScale, mirrorEulerOffset;
    public MoveAnchor center = new MoveAnchor(new Vector2(0.5f, 0.5f), Vector3.zero);
    public readonly List<(CardSign sign, MoveAnchor anchor)> allies = new();
    public readonly List<(CardSign sign, MoveAnchor anchor)> enemies = new();
    public Sprite portrait;
    public string casterName;

    internal static ModularMoveBoard Capture(SpecialMoveRunner runner)
    {
        runner.RefreshFiguresFromScene_SM();
        bool p1 = runner.activeSide == SpecialMoveController.ActiveSide.P1;
        var board = new ModularMoveBoard
        {
            pointZero = runner.PointZero,
            mirrored = !p1,
            mirrorEulerScale = new Vector3(runner.euleroffset_multiplikator_x, runner.euleroffset_multiplikator_y, runner.euleroffset_multiplikator_z),
            mirrorEulerOffset = new Vector3(runner.euleroffset_extraoffset_x, runner.euleroffset_extraoffset_y, runner.euleroffset_extraoffset_z)
        };
        bool ownerP1 = runner.sourceOwner == SpecialMoveController.ActiveSide.P1;
        var source = runner.ResolveSourceCaster();
        var visualFigure = runner.VisualFigure;
        var display = source ? source.GetComponent<Display_Figure>() : null;
        var bases = PlayerBaseController.current;
        MoveAnchor base1 = Project(bases ? bases.p1EffectAnchor : null) ?? Project(ObjectTransform(runner.Player1));
        MoveAnchor base2 = Project(bases ? bases.p2EffectAnchor : null) ?? Project(ObjectTransform(runner.Player2));
        board.ownBase = p1 ? base1 : base2;
        board.enemyBase = p1 ? base2 : base1;
        board.center = Project(ObjectTransform(runner.Central_Effect_Position)) ?? board.center;
        var sideAnchor = ownerP1 ? runner.P1_Effect_Position : runner.P2_Effect_Position;
        board.caster = FigureAnchor(source) ?? Project(ObjectTransform(sideAnchor));
        if (display)
        {
            board.currentTarget = FigureAnchor(display.FIGURE_TARGET);
            board.portrait = display.FigurePortraitSprite;
            board.casterName = display.FIGURE_NAME;
        }
        else if (visualFigure)
        {
            board.portrait = visualFigure.FigurePortraitSprite;
            board.casterName = visualFigure.FIGURE_NAME;
        }
        else if (runner.SourceSpell)
        {
            board.portrait = runner.SourceSpell.ArtworkSprite;
            board.casterName = runner.SourceSpell.DisplayNameOverride;
        }
        CaptureFigures(p1 ? runner.Figures_P1 : runner.Figures_P2, board.allies);
        CaptureFigures(p1 ? runner.Figures_P2 : runner.Figures_P1, board.enemies);
        return board;
    }

    private static Transform ObjectTransform(GameObject go) => go ? go.transform : null;

    private static MoveAnchor FigureAnchor(GameObject obj)
    {
        if (!obj) return null;
        var display = obj.GetComponent<Display_Figure>();
        return Project(SpecialMoveRunner.GetFigureEffectAnchor(obj), obj.transform,
            display && display.MeshAnchor ? display.MeshAnchor : obj.transform.Find("Model"));
    }

    private static MoveAnchor Project(Transform anchor, Transform figure = null, Transform model = null)
    {
        if (!anchor || Screen.width <= 0 || Screen.height <= 0) return null;
        var canvas = anchor.GetComponentInParent<Canvas>();
        if (canvas) canvas = canvas.rootCanvas;
        Camera camera = canvas && canvas.worldCamera ? canvas.worldCamera : Camera.main;
        Vector3 screen;
        if (canvas && canvas.renderMode == RenderMode.ScreenSpaceOverlay) screen = anchor.position;
        else
        {
            if (!camera) return null;
            screen = camera.WorldToScreenPoint(anchor.position);
            if (screen.z <= 0) return null;
        }
        return new MoveAnchor(new Vector2(screen.x / Screen.width, 1f - screen.y / Screen.height), anchor.position, anchor, figure, model);
    }

    private static void CaptureFigures(GameObject[] figures, List<(CardSign, MoveAnchor)> result)
    {
        if (figures == null) return;
        foreach (var figure in figures)
        {
            if (!figure || !figure.activeInHierarchy || !figure.TryGetComponent(out Display_Figure display)) continue;
            if (!Enum.TryParse(display.FIGURE_TYPE, out CardSign sign)) continue;
            var point = FigureAnchor(figure);
            if (point != null) result.Add((sign, point));
        }
    }

    public void GetTargets(ModularMoveCue cue, List<MoveAnchor> result)
    {
        result.Clear();
        if (cue.target == MoveVisualTarget.OwnFigures || cue.target == MoveVisualTarget.EnemyFigures)
        {
            var figures = cue.target == MoveVisualTarget.OwnFigures ? allies : enemies;
            foreach (var figure in figures)
                if (cue.sign == CardSign.None || cue.sign == figure.sign) result.Add(figure.anchor);
            return;
        }
        MoveAnchor target = cue.target switch
        {
            MoveVisualTarget.Caster => caster,
            MoveVisualTarget.CurrentTarget => currentTarget,
            MoveVisualTarget.OwnBase => ownBase,
            MoveVisualTarget.EnemyBase => enemyBase,
            MoveVisualTarget.BoardCenter => center,
            _ => null
        };
        if (target != null) result.Add(target);
    }
}
