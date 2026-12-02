using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Image = UnityEngine.UIElements.Image;

// The Maker and the live board sample the same timeline and draw the same visual tree.
public sealed class ModularMoveView : VisualElement
{
    public enum Part { Complete, Intro, Effects }
    private sealed class Beat
    {
        public ModularMoveCue cue;
        public float start, end, contact;
        public readonly List<MoveAnchor> targets = new();
    }

    private readonly FigureIntroSettings settings;
    private readonly ModularMoveBoard board;
    private readonly bool reduced;
    private readonly List<Beat> beats = new();
    private readonly List<Image> marks = new();
    private readonly List<Image> flares = new();
    private readonly Image portrait;
    private readonly Label title, credit;
    private readonly float intro;
    private readonly ModularMoveTheme introTheme;
    private float time, progress, introAlpha;
    private Beat active;
    private int nextContact;

    public float Duration { get; }
    public float MoveStartTime { get; }
    internal bool WaitingForMoveStart => time < MoveStartTime;
    public ModularWorldSequence World { get; }
    private float Unit => Mathf.Min(contentRect.width / 900f, contentRect.height / 510f);
    private Vector2 At(Vector2 normalized) => Vector2.Scale(normalized, contentRect.size);
    private Vector2 Source => At((board.caster ?? board.center).screen);

    public ModularMoveView(SpecialMove move, ModularMoveBoard board, bool reduced = false, Part part = Part.Complete)
    {
        this.board = board;
        this.reduced = reduced;
        settings = move.IntroSettings;
        World = new ModularWorldSequence(board);
        pickingMode = PickingMode.Ignore;
        this.StretchToParentSize();
        style.overflow = Overflow.Hidden;
        intro = part != Part.Effects && settings.cinematicIntroduction && !reduced ? Mathf.Max(0.05f, settings.introDuration) : 0;
        MoveStartTime = intro > 0 ? settings.MoveStartTime(intro) : 0;
        float cursor = MoveStartTime;
        bool includeEffects = move.IsModular() && part != Part.Intro;
        int maxTargets = 0;
        foreach (var cue in (includeEffects ? move.presentation.sequence : null) ?? Array.Empty<ModularMoveCue>())
        {
            if (cue == null) continue;
            if (cue.kind == MoveCueKind.CustomAnimation)
            {
                if (!reduced && cue.customAnimation && !cue.customAnimation.IsModular())
                {
                    cursor += cue.Delay;
                    World.AddSound(cursor, cue.cueSound ? cue.cueSound : cue.customAnimation.SPECIALMOVE_SOUND);
                    cursor = World.AddAnimations(cursor, cue.customAnimation);
                }
                continue;
            }
            var beat = new Beat { cue = cue, start = cursor + cue.Delay };
            board.GetTargets(cue, beat.targets);
            if (beat.targets.Count > 0) World.AddSound(beat.start, cue.cueSound);
            if (!reduced && cue.kind == MoveCueKind.ParticlePrefab) World.AddPrefab(beat.start, cue, beat.targets);
            beat.end = beat.start + cue.Duration;
            beat.contact = beat.start + cue.Contact * cue.Duration;
            beats.Add(beat);
            cursor = beat.end;
            maxTargets = Mathf.Max(maxTargets, beat.targets.Count);
        }
        float effectsEnd = includeEffects && !reduced ? World.AddAnimations(cursor, move) : cursor;
        Duration = Mathf.Max(intro, effectsEnd);
        introTheme = settings.theme;
        if (!introTheme && move.IsModular() && move.presentation.sequence != null)
            foreach (var cue in move.presentation.sequence)
                if (cue != null && cue.kind != MoveCueKind.CustomAnimation) { introTheme = cue.themeOverride; break; }
        for (int i = 0; i < maxTargets; i++) flares.Add(AddImage(null));
        for (int i = 0; i < maxTargets; i++) marks.Add(AddImage(null));
        portrait = AddImage(board.portrait);
        var font = Resources.Load<Font>("EnviromentAssest/Imported_Fonts/GrenzeGotisch-VariableFont_wght");
        title = AddLabel(string.IsNullOrWhiteSpace(move.SPECIALMOVE_TITLE) ? move.name : move.SPECIALMOVE_TITLE, font);
        credit = AddLabel(board.casterName, font);
        generateVisualContent += Paint;
        RegisterCallback<GeometryChangedEvent>(_ => SetTime(time));
        SetTime(0);
    }

    private Image AddImage(Sprite sprite)
    {
        var image = new Image { sprite = sprite, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
        image.style.position = Position.Absolute;
        Add(image);
        return image;
    }

    private Label AddLabel(string value, Font font)
    {
        var label = new Label(value ?? "") { pickingMode = PickingMode.Ignore, enableRichText = false };
        label.style.position = Position.Absolute;
        label.style.unityTextAlign = TextAnchor.MiddleLeft;
        label.style.whiteSpace = WhiteSpace.NoWrap;
        label.style.overflow = Overflow.Hidden;
        label.style.textOverflow = TextOverflow.Ellipsis;
        if (font) label.style.unityFontDefinition = FontDefinition.FromFont(font);
        Add(label);
        return label;
    }

    // Dispatch each crossed contact once, including when one frame spans several short cues.
    public void Advance(float elapsed, Action<ModularMoveCue> onContact)
    {
        while (nextContact < beats.Count && beats[nextContact].contact <= elapsed)
        {
            var beat = beats[nextContact++];
            if (beat.targets.Count > 0) onContact?.Invoke(beat.cue);
        }
        SetTime(elapsed);
    }

    public void SetTime(float elapsed)
    {
        time = Mathf.Max(0, elapsed);
        active = null;
        foreach (var beat in beats)
        {
            if (time < beat.start) break;
            if (time >= beat.end) continue;
            if (!reduced && beat.cue.kind == MoveCueKind.ParticlePrefab) break;
            active = beat;
            progress = (time - beat.start) / beat.cue.Duration;
            break;
        }
        float phase = intro > 0 ? Mathf.Clamp01(time / intro) : 1f;
        introAlpha = Envelope(phase, 0.16f, 0.72f);
        LayoutIntro(phase);
        LayoutMarks();
        MarkDirtyRepaint();
    }

    private void LayoutIntro(float phase)
    {
        float u = Unit, w = contentRect.width, h = contentRect.height;
        bool show = introAlpha > 0 && u > 0;
        title.visible = credit.visible = show;
        portrait.visible = show && board.portrait;
        if (!show) return;
        float slide = (1 - Ease(phase / 0.43f)) * 40 * u;
        float x = 0.36f * w - slide;
        float width = 0.60f * w;
        Place(title, x, h * 0.455f, width, 60 * u);
        Place(credit, x + 2 * u, h * 0.455f - 20 * u, width, 24 * u);
        float fontSize = Mathf.Clamp(42f - Mathf.Max(0, title.text.Length - 19) * 0.8f, 23f, 42f);
        title.style.fontSize = u * fontSize;
        title.style.color = new Color(1, 0.95f, 0.81f);
        credit.style.fontSize = u * 15f;
        credit.style.color = introTheme ? introTheme.secondary : Gold;
        title.style.opacity = credit.style.opacity = portrait.style.opacity = introAlpha;
        if (board.portrait)
        {
            float zoom = settings.portraitAnimation == PortraitMotion.PushIn ? 0.88f + 0.23f * Ease(phase) : 1;
            float dx = settings.portraitAnimation == PortraitMotion.Drift ? (phase - 0.5f) * 38 * u : 0;
            float side = 180 * u * zoom;
            Place(portrait, w * 0.24f - side / 2 + dx, h * 0.49f - side / 2, side, side);
        }
    }

    private static void Place(VisualElement element, float x, float y, float width, float height)
    {
        element.style.left = x;
        element.style.top = y;
        element.style.width = width;
        element.style.height = height;
    }

    private void LayoutMarks()
    {
        var theme = active != null && active.cue.themeOverride ? active.cue.themeOverride : settings.theme;
        for (int i = 0; i < marks.Count; i++)
        {
            var mark = marks[i];
            var flare = flares[i];
            if (active == null || i >= active.targets.Count || !(Unit > 0))
            {
                mark.visible = flare.visible = false;
                continue;
            }
            var cue = active.cue;
            float t = TargetPhase(i);
            float radius = Unit * 16 * Mathf.Clamp(cue.scale, 0.2f, 3f);
            Vector2 pos = Focus(cue.pattern, Source, At(active.targets[i].screen), t);
            float alpha = Envelope(t, 0.13f, 0.65f) * Mathf.Clamp01(cue.intensity) * Mathf.Clamp01(cue.opacity);
            bool showFlare = theme && theme.flare;
            flare.visible = showFlare;
            if (showFlare)
            {
                flare.image = theme.flare;
                flare.tintColor = cue.overrideColors ? cue.primary : theme.primary;
                flare.style.opacity = alpha;
                float size = radius * (4.5f + Mathf.Clamp(cue.intensity, 0, 2) + 0.6f * Mathf.Sin(t * Mathf.PI));
                Place(flare, pos.x-size/2, pos.y-size/2, size, size);
            }
            bool manifestation = cue.pattern == MovePattern.Transformation || cue.pattern == MovePattern.Summon;
            Sprite sprite = theme ? theme.sigil : null;
            if (manifestation)
            {
                sprite = cue.apparition ? cue.apparition : board.portrait ? board.portrait : sprite;
                radius *= 1 + 2.2f * Ease(t / 0.55f);
                if (cue.pattern == MovePattern.Summon) pos.y -= Unit * 25 * Ease(t);
            }
            mark.visible = sprite;
            mark.sprite = sprite;
            mark.style.opacity = alpha * 0.92f;
            Place(mark, pos.x - radius, pos.y - radius, radius * 2, radius * 2);
        }
    }

    private float TargetPhase(int index)
    {
        if (active.cue.pattern != MovePattern.MultiTarget || active.targets.Count < 2) return progress;
        float delay = 0.34f * index / (active.targets.Count - 1);
        return Mathf.Clamp01((progress - delay) / 0.66f);
    }

    private static Vector2 Focus(MovePattern pattern, Vector2 source, Vector2 target, float t)
    {
        float travel = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 0.78f));
        if (pattern == MovePattern.Drain) return Vector2.Lerp(target, source, travel);
        if (pattern == MovePattern.Projectile) return Vector2.Lerp(source, target, travel);
        return target;
    }

    private static readonly Color Gold = new Color(0.83f, 0.68f, 0.39f);
    private static float Ease(float t) => 1 - Mathf.Pow(1 - Mathf.Clamp01(t), 3);
    private static float Envelope(float t, float attack, float release) =>
        Mathf.SmoothStep(0, 1, t / attack) * (1 - Mathf.SmoothStep(0, 1, (t - release) / (1 - release)));
    private static Color Fade(Color c, float amount) { c.a *= Mathf.Clamp01(amount); return c; }
    private static Vector2 Direction(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

    private void Paint(MeshGenerationContext context)
    {
        var pen = context.painter2D;
        float u = Unit;
        if (u <= 0) return;
        if (introAlpha > 0) PaintIntro(pen, u);
        if (active == null) return;
        var cue = active.cue;
        var theme = cue.themeOverride ? cue.themeOverride : settings.theme;
        Color color = cue.overrideColors ? cue.primary : theme ? theme.primary : Gold;
        Color light = cue.overrideColors ? cue.secondary : theme ? theme.secondary : Color.white;
        for (int i = 0; i < active.targets.Count; i++)
        {
            float t = TargetPhase(i);
            if (t <= 0 || t >= 1) continue;
            float strength = Mathf.Clamp(cue.intensity, 0, 2);
            float alpha = Envelope(t, 0.1f, 0.72f) * Mathf.Clamp01(strength) * Mathf.Clamp01(cue.opacity);
            var target = At(active.targets[i].screen);
            float r = Mathf.Clamp(cue.scale, 0.2f, 3) * u * (24 + 8 * strength);
            PaintPattern(pen, cue.pattern, Source, target, t, r, Fade(color, alpha), Fade(light, alpha));
            int count = Mathf.Clamp(cue.particles, 0, reduced ? 4 : 24);
            PaintMotes(pen, Focus(cue.pattern, Source, target, t), theme ? theme.motion : MotifMotion.Sparks,
                t, r, count, Fade(light, alpha * 0.87f));
        }
    }

    private void PaintIntro(Painter2D pen, float u)
    {
        float w = contentRect.width, h = contentRect.height;
        float phase = time / intro;
        Color accent = introTheme ? introTheme.primary : Gold;
        Quad(pen, Vector2.zero, new Vector2(w, 0), new Vector2(w, h), new Vector2(0, h),
            new Color(0.025f, 0.019f, 0.035f, 0.32f * introAlpha));
        if (settings.cameraEffect == MoveCameraEffect.FocusIris)
        {
            float edge = 0.063f * h * Ease(introAlpha);
            Quad(pen, Vector2.zero, new(w, 0), new(w, edge), new(0, edge), Fade(Color.black, 0.72f * introAlpha));
            Quad(pen, new(0, h-edge), new(w, h-edge), new(w, h), new(0, h), Fade(Color.black, 0.72f * introAlpha));
        }
        float right = w * (0.60f + 0.40f * Ease(phase / 0.30f));
        float top = h * 0.36f, bottom = h * 0.635f;
        Quad(pen, new(0, top), new(right, top-5*u), new(right-62*u, bottom-5*u), new(0, bottom),
            Fade(new Color(0.08f, 0.064f, 0.083f), introAlpha * 0.94f));
        Line(pen, new(0, top), new(right, top-5*u), u, Fade(accent, introAlpha));
        Line(pen, new(0, bottom), new(right-62*u, bottom-5*u), 1.4f*u, Fade(Gold, introAlpha));
        var seal = new Vector2(w * 0.24f, h * 0.49f);
        Ring(pen, seal, (73 + 7 * phase) * u, 2*u, Fade(accent, introAlpha * 0.8f), 40 * phase, 300);
        Ring(pen, seal, 85*u, u, Fade(Gold, introAlpha), -65 * phase, 225);
        if (board.caster != null)
        {
            Halo(pen, Source, (24 + 14 * phase) * u, Fade(accent, introAlpha));
            Ring(pen, Source, (30 + 13 * phase) * u, 2*u, Fade(Gold, introAlpha));
        }
    }

    private void PaintPattern(Painter2D pen, MovePattern pattern, Vector2 source, Vector2 target,
        float t, float r, Color color, Color light)
    {
        Vector2 focus = Focus(pattern, source, target, t);
        float u = Unit;
        switch (pattern)
        {
            case MovePattern.Projectile:
            case MovePattern.Drain:
                Vector2 tail = Focus(pattern, source, target, Mathf.Max(0, t - 0.19f));
                Line(pen, tail, focus, 0.33f*r, Fade(color, 0.36f));
                Line(pen, tail, focus, 0.095f*r, light);
                Halo(pen, focus, r, color);
                if (t > 0.71f) Ring(pen, focus, r * (0.24f + 3*(t-0.71f)), 2*u, light);
                break;
            case MovePattern.Beam:
            case MovePattern.MultiTarget:
                var end = Vector2.Lerp(source, target, Ease(t / 0.28f));
                Line(pen, source, end, r * 0.48f, Fade(color, 0.26f));
                Line(pen, source, end, r * 0.18f, color);
                Line(pen, source, end, r * 0.055f, light);
                Halo(pen, end, r * 0.78f, color);
                break;
            case MovePattern.Curse:
            case MovePattern.Shield:
            case MovePattern.Aura:
                Halo(pen, target, r * 1.45f, Fade(color, 0.75f));
                float spin = pattern == MovePattern.Curse ? -100*t : 60*t;
                int sides = pattern == MovePattern.Shield ? 6 : pattern == MovePattern.Curse ? 3 : 0;
                if (sides > 0)
                {
                    for (int j = 0; j < sides; j++)
                    {
                        float a = spin * Mathf.Deg2Rad + (2*Mathf.PI*j / sides);
                        Line(pen, target + Direction(a)*r, target + Direction(a+2*Mathf.PI/sides)*r, 2*u, light);
                    }
                }
                Ring(pen, target, 1.17f*r, 2*u, color, spin, 278);
                Ring(pen, target, 1.32f*r, u, light, -2*spin, 175);
                break;
            case MovePattern.Transformation:
            case MovePattern.Summon:
                float open = Ease(t / 0.45f);
                Halo(pen, target, r * (1 + 0.8f * open), color);
                Ring(pen, target, r * (0.45f + open), 2*u, light, 160*t, 275);
                if (pattern == MovePattern.Summon)
                {
                    for (int j = -2; j <= 2; j++)
                    {
                        var foot = target + new Vector2(j * r * 0.35f, r * 0.5f);
                        Line(pen, foot, foot + Vector2.down * r * open * (2.3f - Mathf.Abs(j)*0.4f), 2*u, color);
                    }
                }
                else Ring(pen, target, r * (2f - open), 3*u, color, -160*t, 300);
                break;
            case MovePattern.Global:
            case MovePattern.Area:
            case MovePattern.Pulse:
                float range = pattern == MovePattern.Global ? contentRect.size.magnitude :
                    pattern == MovePattern.Area ? 4*r : 2.4f*r;
                float radius = Mathf.Max(u, range * Ease(t));
                Ring(pen, target, radius, r * 0.27f, Fade(color, 0.42f));
                Ring(pen, target, radius, 2*u, light);
                Ring(pen, target, radius * 0.73f, 2*u, color);
                break;
            case MovePattern.Explosion:
            case MovePattern.Impact:
                float burst = (pattern == MovePattern.Explosion ? 1.9f : 0.95f) * r;
                Halo(pen, target, burst * (1.36f-t*0.7f), color);
                Ring(pen, target, Mathf.Max(u, burst * Ease(t)), (3f-2f*t)*u, light);
                for (int j = 0; j < 6; j++)
                {
                    var ray = Direction(j * Mathf.PI/3 + 0.25f);
                    Line(pen, target + ray*burst*t, target + ray*burst*(0.6f+t), 1.6f*u, light);
                }
                break;
        }
    }

    private static void PaintMotes(Painter2D pen, Vector2 center, MotifMotion motion, float t, float radius,
        int count, Color color)
    {
        for (int i = 0; i < count; i++)
        {
            float life = Mathf.Repeat(t + i * 0.618034f, 1f);
            float angle = i * 2.39996f + (motion == MotifMotion.Wisps ? life * 2.5f : 0f);
            Vector2 dir = Direction(angle);
            Vector2 p = center + dir * radius * (0.38f + life);
            if (motion == MotifMotion.Embers) p.y -= radius * life * life;
            var tint = Fade(color, Mathf.Sin(life * Mathf.PI));
            if (motion == MotifMotion.Crystals)
            {
                Vector2 side = new Vector2(-dir.y, dir.x) * radius * 0.055f;
                Quad(pen, p-dir*radius*0.15f, p+side, p+dir*radius*0.15f, p-side, tint);
            }
            else Line(pen, p, p + dir*radius*(motion == MotifMotion.Sparks ? 0.22f : 0.09f), radius*0.055f, tint);
        }
    }

    private static void Halo(Painter2D pen, Vector2 center, float radius, Color tint)
    {
        for (int i = 4; i > 0; i--)
        {
            pen.fillColor = Fade(tint, i == 1 ? 0.75f : 0.12f);
            pen.BeginPath();
            pen.Arc(center, radius * i / 4, 0, 360);
            pen.Fill();
        }
    }

    private static void Line(Painter2D pen, Vector2 a, Vector2 b, float width, Color tint)
    {
        pen.strokeColor = tint;
        pen.lineWidth = width;
        pen.BeginPath();
        pen.MoveTo(a);
        pen.LineTo(b);
        pen.Stroke();
    }

    private static void Ring(Painter2D pen, Vector2 center, float radius, float width, Color tint,
        float start = 0, float sweep = 360)
    {
        pen.strokeColor = tint;
        pen.lineWidth = width;
        pen.BeginPath();
        pen.Arc(center, radius, start, start+sweep);
        pen.Stroke();
    }

    private static void Quad(Painter2D pen, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
    {
        pen.fillColor = tint;
        pen.BeginPath();
        pen.MoveTo(a);
        pen.LineTo(b);
        pen.LineTo(c);
        pen.LineTo(d);
        pen.ClosePath();
        pen.Fill();
    }
}
