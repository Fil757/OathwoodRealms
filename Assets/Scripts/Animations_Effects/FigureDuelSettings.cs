using System;
using UnityEngine;

namespace TCG
{
    [Serializable]
    internal sealed class FigureDuelSettings
    {
        internal enum Swing { Alternate, WeightedRandom, Left, Right, Straight }

        [Serializable]
        internal sealed class Movement
        {
            [Tooltip("Multiplier for all attack movement durations; 0.5 plays twice as fast.")]
            [Range(0.5f, 2f)] public float durationMultiplier = 1f;
            [Range(0.02f, 0.25f)] public float anticipationDuration = 0.095f;
            [Range(0f, 350f)] public float anticipationDistance = 112f;
            [Range(0.04f, 0.35f)] public float attackDuration = 0.16f;
            [Tooltip("Maximum reach from the resting silhouette in board units.")]
            [Range(0f, 1000f)] public float attackDistance = 460f;
            [Range(0f, 220f)] public float arcHeight = 82f;
            [Range(0f, 220f)] public float lateralSwing = 114f;
            [Tooltip("Pitch, mirrored yaw and mirrored roll, relative to the attack direction.")]
            public Vector3 anticipationTilt = new Vector3(33f, 18f, 20f);
            public Vector3 contactTilt = new Vector3(-9f, -8f, -11f);
            [Tooltip("Normalized travel. End steeply to snap into the contact pose.")]
            public AnimationCurve attackEase = new AnimationCurve(new Keyframe(0f, 0f, 0.15f, 0.15f),
                new Keyframe(1f, 1f, 2.45f, 2.45f));
            public Swing swing = Swing.Alternate;
            [Tooltip("Relative weights for left, right and straight when using Weighted Random.")]
            public Vector3 swingWeights = new Vector3(1f, 1f, 0.28f);
            [Range(0f, 100f)] public float reboundDistance = 42f;
            [Range(0.01f, 0.15f)] public float reboundDuration = 0.045f;
            [Range(0.02f, 0.35f)] public float returnDuration = 0.105f;
            public AnimationCurve returnEase = new AnimationCurve(new Keyframe(0f, 0f, 0.6f, 0.6f),
                new Keyframe(1f, 1f, 0f, 0f));
        }

        [Serializable]
        internal sealed class CameraImpulse
        {
            public bool enabled = true;
            [Tooltip("Approximate displacement in screen pixels at a height of 1080.")]
            [Range(0f, 32f)] public float intensity = 19f;
            [Range(0.02f, 0.28f)] public float duration = 0.145f;
            [Range(5f, 38f)] public float frequency = 21f;
            [Tooltip("0 gives a transverse impulse; 1 emphasizes the attack direction.")]
            [Range(0f, 1f)] public float directionalShake = 0.78f;
            [Range(0f, 3f)] public float rollDegrees = 0.8f;
            public AnimationCurve falloff = new AnimationCurve(new Keyframe(0f, 1f, -2.6f, -2.6f),
                new Keyframe(1f, 0f, 0f, 0f));
        }

        [Serializable]
        internal sealed class HitReaction
        {
            [Tooltip("Holds the attacking miniature at contact. Uses no global time-scale change.")]
            public bool enableHitStop = true;
            [Range(0f, 0.09f)] public float hitStopDuration = 0.035f;
            [Range(0f, 45f)] public float targetShakeIntensity = 13f;
            [Range(0f, 0.27f)] public float targetShakeDuration = 0.135f;
            [Range(0f, 90f)] public float knockbackDistance = 32f;
            [Range(0.01f, 0.16f)] public float knockbackDuration = 0.04f;
            [Range(0.01f, 0.3f)] public float knockbackRecovery = 0.125f;
            public bool enableFlash = true;
            [Range(0f, 1f)] public float flashIntensity = 0.73f;
            [Range(0f, 0.18f)] public float flashDuration = 0.075f;
            public Color flashColor = new Color(1f, 0.87f, 0.62f);
        }

        [Serializable]
        internal sealed class VisualEffects
        {
            public bool enabled = true;
            [Tooltip("Optional additional burst. Root supplies the particle renderer and shape; playback is a manual single burst.")]
            public ParticleSystem particlePrefab;
            [Range(0, 40)] public int particleCount = 15;
            [Range(0.1f, 3f)] public float particleScale = 1f;
            [Range(0.02f, 0.35f)] public float particleLifetime = 0.175f;
            public Color impactColor = new Color(1f, 0.57f, 0.25f);
            public bool enableShockwave = true;
            [Range(0f, 1f)] public float shockwaveIntensity = 0.74f;
            [Range(0f, 200f)] public float shockwaveRadius = 102f;
            [Range(0.02f, 0.35f)] public float shockwaveDuration = 0.13f;
        }

        [Serializable]
        internal sealed class Audio
        {
            public bool enabled = true;
            [Tooltip("Empty fields use Attack_Windup, Damage and the existing Guard Sound.")]
            public AudioClip attackSound, impactSound;
            [Range(0f, 1f)] public float volume = 0.92f;
            [Range(0.5f, 2f)] public float pitch = 1f;
            [Range(0f, 0.3f)] public float randomPitch = 0.07f;
            [Tooltip("Delay of each cue from its own windup or impact beat.")]
            [Range(0f, 0.12f)] public float delay;
        }

        [Serializable]
        internal sealed class Timing
        {
            [Tooltip("Fraction of Attack Duration at which the miniature reaches the contact pose.")]
            [Range(0.5f, 1f)] public float impactTiming = 1f;
            [Range(0f, 0.12f)] public float damagePopupDelay;
            [Range(0f, 0.12f)] public float vfxDelay;
            [Range(0f, 0.12f)] public float cameraShakeDelay;
            [Tooltip("Additional visual hold before rebound.")]
            [Range(0f, 0.10f)] public float recoveryDelay;
            [Tooltip("Scales presentation only. Damage, cost and defense are unaffected.")]
            [Range(0.5f, 1.5f)] public float impactMultiplier = 1f;
        }

        public Movement movement = new Movement();
        public CameraImpulse cameraShake = new CameraImpulse();
        public HitReaction hitReaction = new HitReaction();
        public VisualEffects visualEffects = new VisualEffects();
        public Audio audio = new Audio();
        public Timing timing = new Timing();

        private static readonly System.Random VisualRandom = new System.Random();

        internal static float Random01() => (float)VisualRandom.NextDouble();

        internal float GetSwing(ref bool alternateFromLeft)
        {
            switch (movement.swing)
            {
                case Swing.Left: return -1f;
                case Swing.Right: return 1f;
                case Swing.Straight: return 0f;
                case Swing.WeightedRandom:
                    Vector3 weights = Vector3.Max(Vector3.zero, movement.swingWeights);
                    float value = Random01() * (weights.x + weights.y + weights.z);
                    if (value < weights.x) return -1f;
                    return value < weights.x + weights.y ? 1f : 0f;
                default:
                    alternateFromLeft = !alternateFromLeft;
                    return alternateFromLeft ? -1f : 1f;
            }
        }
    }
}

