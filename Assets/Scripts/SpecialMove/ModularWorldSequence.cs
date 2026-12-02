using System.Collections.Generic;
using UnityEngine;

// Timed presentation commands only. No rules, selection callbacks or costs enter this list.
public sealed class ModularWorldSequence
{
    internal sealed class Entry
    {
        public float start, duration;
        public MoveAnchor target;
        public ModularMoveCue cue;
        public SpecialMoveAnimations animation;
        public SoundProfile sound;
    }

    internal readonly ModularMoveBoard board;
    internal readonly List<Entry> entries = new();
    internal ModularWorldSequence(ModularMoveBoard board) => this.board = board;

    internal void AddSound(float start, SoundProfile sound)
    {
        if (sound) entries.Add(new Entry { start = start, sound = sound });
    }

    internal void AddPrefab(float start, ModularMoveCue cue, List<MoveAnchor> targets)
    {
        if (!cue.particlePrefab) return;
        foreach (var target in targets)
            entries.Add(new Entry { start = start, duration = cue.Duration, cue = cue, target = target });
    }

    internal float AddAnimations(float cursor, SpecialMove move)
    {
        if (move.Stats == null) return cursor;
        foreach (var step in move.Stats)
        {
            if (step == null || step.IsSequence() || step.SpecialAnimations == null || step.SpecialAnimations.Length == 0) continue;
            float end = cursor;
            foreach (var animation in step.SpecialAnimations)
            {
                if (animation == null) continue;
                var target = ResolveActor(animation);
                var entry = new Entry { start = cursor, target = target, animation = animation };
                entry.duration = Mathf.Max(MotionDuration(animation), ParticleDuration(animation),
                    animation.SPECIALMOVE_USE_SHAKE ? animation.SPECIALMOVE_SHAKE_DURATION : 0);
                // A gap also provides an explicit holding time for looping particle prefabs.
                entry.duration = Mathf.Max(entry.duration, animation.SPECIALMOVE_ANIMATION_TIMEGAP);
                entries.Add(entry);
                end = Mathf.Max(end, cursor + entry.duration);
                cursor += Mathf.Max(0, animation.SPECIALMOVE_ANIMATION_TIMEGAP);
            }
            cursor = Mathf.Max(end, cursor) + Mathf.Max(0, step.TIME_GAP_TO_NEXT);
        }
        return cursor;
    }

    private static float ParticleDuration(SpecialMoveAnimations anim)
    {
        if (!anim.useParticle || !anim.SPECIALMOVE_ANIMATION) return 0;
        float duration = anim.SPECIALMOVE_PARTICLE_MOVEMENT == ParticleMovementMode.Move
            ? anim.SPECIALMOVE_PARTICLE_MOVE_TIME : 0;
        if (anim.SPECIALMOVE_ANIMATION_TIMEGAP > 0) return Mathf.Max(duration, anim.SPECIALMOVE_ANIMATION_TIMEGAP);
        // Without an authored hold, let a one-shot finish. Looping emitters need a finite presentation window.
        foreach (var emitter in anim.SPECIALMOVE_ANIMATION.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = emitter.main;
            float window = main.loop ? 1f : main.duration + CurveMaximum(main.startLifetime);
            duration = Mathf.Max(duration, (window + CurveMaximum(main.startDelay)) / Mathf.Max(0.01f, main.simulationSpeed));
        }
        return duration;
    }

    private static float CurveMaximum(ParticleSystem.MinMaxCurve value)
    {
        if (value.mode == ParticleSystemCurveMode.Constant) return value.constant;
        if (value.mode == ParticleSystemCurveMode.TwoConstants) return Mathf.Max(value.constantMin, value.constantMax);
        float max = 0;
        for (int i = 0; i <= 16; i++) max = Mathf.Max(max, value.Evaluate(i / 16f, 0), value.Evaluate(i / 16f, 1));
        return max;
    }

    private MoveAnchor ResolveActor(SpecialMoveAnimations anim)
    {
        bool opponent = anim.SPECIALMOVE_ANIMATION_TARGETED_PLAYER == TargetedPlayer.Opponent;
        var sign = anim.SPECIALMOVE_ANIMATION_TARGETED_SIGN;
        if (sign == CardSign.None) return opponent ? board.currentTarget : board.caster;
        foreach (var actor in opponent ? board.enemies : board.allies)
            if (actor.sign == sign) return actor.anchor;
        return null;
    }

    internal static float MotionDuration(SpecialMoveAnimations anim) => anim.SPECIALMOVE_ANIMATION_FIGURE_ANIMATION switch
    {
        FigureAnimation.Hover => 2 * Mathf.Max(0, anim.FIGURE_hoverTime) + Mathf.Max(0, anim.FIGURE_hover_stayTime),
        FigureAnimation.Stomp => anim.FIGURE_stompTime,
        FigureAnimation.Attack => 1.6f * anim.FIGURE_attackTime,
        FigureAnimation.Shake => anim.FIGURE_shakeTime,
        FigureAnimation.CustomTransform or FigureAnimation.BackToDefault => anim.FIGURE_ct_time,
        _ => 0
    };

    internal Vector3 ScenePoint(Vector3 offset)
    {
        if (board.mirrored) offset = new Vector3(-offset.x, -offset.y, offset.z);
        return board.pointZero ? board.pointZero.TransformPoint(offset) : board.center.Position + offset;
    }
}
