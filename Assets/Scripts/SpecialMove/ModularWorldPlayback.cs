using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using Entry = ModularWorldSequence.Entry;

// Uses the presentation clock for model poses and native particle simulation in both the match and preview.
public sealed class ModularWorldPlayback : IDisposable
{
    private readonly ModularWorldSequence sequence;
    private readonly Transform host;
    private readonly bool preview;
    private readonly Action<SoundProfile, Transform> sound;
    private readonly Action<float, float> shake;
    private readonly List<Particles> particles = new();
    private readonly List<Motion> motions = new();
    private readonly Dictionary<Transform, Pose> rest = new();
    private int next;

    public ModularWorldPlayback(ModularWorldSequence sequence, Transform host, bool preview,
        Action<SoundProfile, Transform> sound = null, Action<float, float> shake = null)
    {
        this.sequence = sequence;
        this.host = host;
        this.preview = preview;
        this.sound = sound;
        this.shake = shake;
    }

    public void Advance(float time)
    {
        while (next < sequence.entries.Count && sequence.entries[next].start <= time)
        {
            var entry = sequence.entries[next++];
            Sample(entry.start);
            Begin(entry);
        }
        Sample(time);
    }

    private void Begin(Entry entry)
    {
        if (entry.sound) sound?.Invoke(entry.sound, null);
        var anim = entry.animation;
        if (anim != null)
        {
            if (entry.target == null && (anim.useFigure || anim.SPECIALMOVE_ANIMATION_TARGETED_SIGN != CardSign.None)) return;
            var model = entry.target?.model;
            if (model && anim.SPECIALMOVE_ANIMATION_FIGURE_ANIMATION != FigureAnimation.None)
            {
                if (!rest.TryGetValue(model, out var home)) rest.Add(model, home = new Pose(model));
                motions.RemoveAll(track => track.model == model);
                motions.Add(new Motion(entry, sequence, home));
            }
            if (anim.useSound && anim.SPECIALMOVE_SOUNDPROFILE)
                sound?.Invoke(anim.SPECIALMOVE_SOUNDPROFILE, anim.attachSoundToFigure ? entry.target?.model : null);
            if (anim.SPECIALMOVE_USE_SHAKE) shake?.Invoke(anim.SPECIALMOVE_SHAKE_DURATION, anim.SPECIALMOVE_SHAKE_INTENSITY);
        }
        var prefab = entry.cue?.particlePrefab;
        if (anim != null && anim.useParticle && anim.SPECIALMOVE_ANIMATION) prefab = anim.SPECIALMOVE_ANIMATION.gameObject;
        if (!prefab || entry.duration <= 0 || !prefab.GetComponentInChildren<ParticleSystem>(true)) return;
        if (anim != null && entry.target == null && (anim.SPECIALMOVE_PARTICLE_ROOT == FigureParticleRoot.Figure ||
            (anim.SPECIALMOVE_PARTICLE_MOVEMENT == ParticleMovementMode.Move && anim.SPECIALMOVE_PARTICLE_FROM_ROOT == FigureParticleRoot.Figure))) return;
        particles.Add(new Particles(prefab, entry, sequence, host, preview));
    }

    private void Sample(float time)
    {
        for (int i = motions.Count - 1; i >= 0; i--)
            if (motions[i].Sample(time)) motions.RemoveAt(i);
        for (int i = particles.Count - 1; i >= 0; i--)
        {
            if (!particles[i].Sample(time)) continue;
            particles[i].Dispose();
            particles.RemoveAt(i);
        }
    }

    public void Dispose()
    {
        foreach (var effect in particles) effect.Dispose();
        foreach (var pair in rest)
            if (pair.Key) pair.Value.Apply(pair.Key);
        particles.Clear();
        motions.Clear();
        rest.Clear();
    }

    private struct Pose
    {
        public Vector3 position, scale;
        public Quaternion rotation;
        public Pose(Transform t) { position = t.localPosition; scale = t.localScale; rotation = t.localRotation; }
        public void Apply(Transform t)
        {
            t.SetLocalPositionAndRotation(position, rotation);
            t.localScale = scale;
        }
    }

    private static LTDescr Curve(LeanTweenType type)
    {
        // Sample the same easing library as the custom graph, without registering a global tween.
        var curve = new LTDescr();
        curve.reset();
        curve.to = Vector3.one;
        return curve.setFrom(Vector3.zero).setEase(type);
    }

    private static float SampleCurve(LTDescr curve, float t)
    {
        curve.ratioPassed = Mathf.Clamp01(t);
        return curve.easeMethod().x;
    }

    private sealed class Motion
    {
        public readonly Transform model;
        private readonly Entry entry;
        private readonly Pose start, finish;
        private readonly Vector3 attackDirection;
        private readonly LTDescr curve;
        private readonly float length;

        public Motion(Entry entry, ModularWorldSequence sequence, Pose home)
        {
            this.entry = entry;
            model = entry.target.model;
            start = new Pose(model);
            finish = home;
            var a = entry.animation;
            length = Mathf.Max(0.001f, ModularWorldSequence.MotionDuration(a));
            if (a.SPECIALMOVE_ANIMATION_FIGURE_ANIMATION == FigureAnimation.CustomTransform)
            {
                var figure = entry.target.figure;
                var euler = a.FIGURE_ct_targetEuler;
                if (sequence.board.mirrored) euler.z = -euler.z;
                // Map the authored figure-root pose onto its mesh anchor. The board slot and hitbox stay in place.
                Vector3 delta = sequence.ScenePoint(a.FIGURE_ct_targetPosition) - figure.position;
                finish.position += model.parent.InverseTransformVector(delta);
                Vector3 original = figure.localScale;
                var scale = a.FIGURE_ct_targetScale;
                finish.scale = Vector3.Scale(home.scale, new Vector3(Ratio(scale.x, original.x),
                    Ratio(scale.y, original.y), Ratio(scale.z, original.z)));
                finish.rotation = Quaternion.Inverse(figure.localRotation) * Quaternion.Euler(euler) * home.rotation;
            }
            if (a.SPECIALMOVE_ANIMATION_FIGURE_ANIMATION == FigureAnimation.Attack)
            {
                var dest = a.SPECIALMOVE_ANIMATION_TARGETED_PLAYER == TargetedPlayer.Opponent
                    ? sequence.board.caster : sequence.board.currentTarget;
                if (dest != null) attackDirection = model.parent.InverseTransformDirection(dest.Position - entry.target.Position).normalized;
            }
            if (a.SPECIALMOVE_ANIMATION_FIGURE_ANIMATION is FigureAnimation.CustomTransform or FigureAnimation.BackToDefault)
                curve = Curve(a.FIGURE_ct_tweenType);
        }

        private static float Ratio(float value, float original) => Mathf.Abs(original) > 0.0001f ? value / original : 1;

        public bool Sample(float time)
        {
            if (!model) return true;
            var a = entry.animation;
            float age = Mathf.Max(0, time - entry.start);
            float t = Mathf.Clamp01(age / length);
            Pose pose = start;
            switch (a.SPECIALMOVE_ANIMATION_FIGURE_ANIMATION)
            {
                case FigureAnimation.Hover:
                    float rise = Mathf.Max(0.001f, a.FIGURE_hoverTime);
                    float lift = Mathf.SmoothStep(0, 1, Mathf.Min(age, length-age) / rise);
                    float sway = Mathf.Sin(Mathf.Max(0, age-rise) * Mathf.PI / Mathf.Max(0.03f, a.FIGURE_hover_swayTime));
                    pose.position.z += lift * (a.FIGURE_hoverDistance + a.FIGURE_hover_swayMagnitude * sway);
                    break;
                case FigureAnimation.Stomp:
                    float height = t < 0.5f ? LeanTween.easeOutQuad(0, 1, t * 2) :
                        t < 0.8f ? LeanTween.easeInQuad(1, -0.2f, (t-0.5f)/0.3f) :
                        Mathf.Lerp(-0.2f, 0, (t-0.8f)/0.2f);
                    pose.position.y += height * a.FIGURE_stompHeight;
                    break;
                case FigureAnimation.Attack:
                    float reach = t < 0.625f ? LeanTween.easeOutQuad(0, 1, t / 0.625f) :
                        Mathf.SmoothStep(1, 0, (t-0.625f)/0.375f);
                    pose.position += attackDirection * (reach * a.FIGURE_attackDistance);
                    break;
                case FigureAnimation.Shake:
                    pose.position += new Vector3(Mathf.Sin(t*41), Mathf.Sin(t*57), 0) * ((1-t)*a.FIGURE_shakeMagnitude);
                    break;
                default:
                    float eased = SampleCurve(curve, t);
                    pose.position = Vector3.LerpUnclamped(start.position, finish.position, eased);
                    pose.scale = Vector3.LerpUnclamped(start.scale, finish.scale, eased);
                    pose.rotation = Quaternion.SlerpUnclamped(start.rotation, finish.rotation, eased);
                    break;
            }
            pose.Apply(model);
            return t >= 1;
        }
    }

    private sealed class Particles : IDisposable
    {
        private readonly Entry entry;
        private readonly ModularWorldSequence sequence;
        private readonly GameObject instance;
        private readonly Quaternion authoredRotation;
        private readonly List<ParticleSystem> roots = new();
        private readonly bool preview;
        private readonly LTDescr curve;
        private float age;

        public Particles(GameObject prefab, Entry entry, ModularWorldSequence sequence, Transform host, bool preview)
        {
            this.entry = entry;
            this.sequence = sequence;
            this.preview = preview;
            var a = entry.animation;
            instance = Object.Instantiate(prefab, host, false);
            instance.name = prefab.name;
            var rotation = a != null ? a.SPECIALMOVE_ANIMATION_ROTATION : entry.cue.prefabEuler;
            if (a != null && sequence.board.mirrored && a.use_rot_mirror_effect_for_other_side)
                rotation = Vector3.Scale(rotation, sequence.board.mirrorEulerScale) + sequence.board.mirrorEulerOffset;
            authoredRotation = a != null ? Quaternion.Euler(rotation) :
                Quaternion.Euler(rotation) * prefab.transform.localRotation;
            instance.transform.rotation = authoredRotation;
            var size = a != null ? a.SPECIALMOVE_ANIMATION_SCALE_BY : Vector3.one * Mathf.Max(0.01f, entry.cue.prefabScale);
            if (size == Vector3.zero) size = Vector3.one;
            var worldScale = a != null ? size : Vector3.Scale(prefab.transform.localScale, size);
            var parentScale = host.lossyScale;
            instance.transform.localScale = new Vector3(worldScale.x / parentScale.x,
                worldScale.y / parentScale.y, worldScale.z / parentScale.z);
            if (a != null && a.SPECIALMOVE_PARTICLE_MOVEMENT == ParticleMovementMode.Move)
                curve = Curve(a.SPECIALMOVE_PARTICLE_MOVE_TWEEN);
            instance.transform.position = Position(0);
            instance.SetActive(true);
            var systems = instance.GetComponentsInChildren<ParticleSystem>(true);
            foreach (var system in systems)
            {
                var main = system.main;
                main.stopAction = ParticleSystemStopAction.None;
                // MasterMagicFX uses Local scaling on individual emitters. Scale the complete instance on the board.
                if (main.scalingMode == ParticleSystemScalingMode.Local)
                    main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                // Simulating withChildren starts the entire hierarchy once, including nested emitters.
                var parent = system.transform.parent;
                if (parent == host || !parent.GetComponentInParent<ParticleSystem>()) roots.Add(system);
            }
            foreach (var root in roots) root.Simulate(0, true, true, false);
        }

        private Vector3 LegacyPoint(FigureParticleRoot root, Vector3 offset)
        {
            if (root != FigureParticleRoot.Figure) return sequence.ScenePoint(offset);
            if (sequence.board.mirrored && entry.animation.use_pos_mirror_effect_for_other_side)
                offset = new Vector3(-offset.x, -offset.y, offset.z);
            return entry.target.Position + entry.target.Offset(offset);
        }

        private Vector3 Position(float localTime)
        {
            var a = entry.animation;
            if (a != null)
            {
                var end = LegacyPoint(a.SPECIALMOVE_PARTICLE_ROOT, a.SPECIALMOVE_ANIMATION_POSITION);
                if (curve == null) return end;
                var from = LegacyPoint(a.SPECIALMOVE_PARTICLE_FROM_ROOT, a.SPECIALMOVE_PARTICLE_FROM_POSITION);
                return Vector3.LerpUnclamped(from, end, SampleCurve(curve, localTime / Mathf.Max(0.001f, a.SPECIALMOVE_PARTICLE_MOVE_TIME)));
            }
            var cue = entry.cue;
            var target = entry.target.Position;
            var caster = (sequence.board.caster ?? sequence.board.center).Position;
            if (cue.faceTravel && cue.particlePath != ParticlePath.AtTarget)
            {
                var direction = cue.particlePath == ParticlePath.CasterToTarget ? target - caster : caster - target;
                if (direction.sqrMagnitude > 0.0001f)
                {
                    var forward = direction.normalized;
                    var up = Mathf.Abs(Vector3.Dot(forward, Vector3.up)) > 0.99f ? Vector3.back : Vector3.up;
                    instance.transform.rotation = Quaternion.LookRotation(forward, up) * authoredRotation;
                }
            }
            float t = Mathf.SmoothStep(0, 1, localTime / (entry.duration * cue.Contact));
            var pathPosition = cue.particlePath switch
            {
                ParticlePath.CasterToTarget => Vector3.Lerp(caster, target, t),
                ParticlePath.TargetToCaster => Vector3.Lerp(target, caster, t),
                _ => target
            };
            return pathPosition + cue.prefabOffset;
        }

        public bool Sample(float time)
        {
            if (!instance) return true;
            float nextAge = Mathf.Clamp(time - entry.start, 0, entry.duration);
            instance.transform.position = Position(nextAge);
            if (nextAge > age)
                foreach (var root in roots)
                    if (root) root.Simulate(nextAge-age, true, false, false);
            age = nextAge;
            return age >= entry.duration;
        }

        public void Dispose()
        {
            if (!instance) return;
            instance.SetActive(false);
            if (preview) Object.DestroyImmediate(instance);
            else Object.Destroy(instance);
        }
    }
}
