using System;
using TMPro;
using UnityEngine;

namespace TCG
{
    public enum CutInPlayback { Normal, Shortened, Disabled }
    public enum CutInPhase { Complete, Delay, Entrance, Presentation, Exit, Recovery }

    [Serializable]
    public sealed class CutInTiming
    {
        [Min(0)] public float initialDelay;
        [Min(0)] public float entrance = 0.48f, presentation = 3.2f, exit = 0.34f, beforeMove = 0.06f;
        [Tooltip("Seconds of exit allowed to overlap the existing move intro.")]
        [Min(0)] public float exitOverlap;
        public bool matchVoiceLength = true;
        [Min(0)] public float minimumPresentation = 1.2f, maximumPresentation = 8, voiceTail = 0.2f;
        [Range(0.1f, 4)] public float speed = 1;
        [Min(0)] public float shortenedPresentation = 0.6f;
    }

    [Serializable]
    public sealed class CutInMotion
    {
        public Vector2 entranceDirection = Vector2.right, exitDirection = Vector2.right;
        public bool explicitPositions;
        [Tooltip("Offsets in reference-resolution pixels from the presentation position.")]
        public Vector2 entranceOffset = new Vector2(1000, 0), exitOffset = new Vector2(1000, 40);
        public AnimationCurve entranceCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        public AnimationCurve exitCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [Range(0, 0.3f)] public float overshoot = 0.045f;
        [Range(0, 1)] public float initialOpacity, presentationOpacity = 1, finalOpacity;
        [Min(0.01f)] public float initialScale = 0.96f, presentationScale = 1, finalScale = 1.035f;
        public Vector2 idleAmplitude = new Vector2(1.5f, 1);
        [Min(0)] public float idleFrequency = 0.32f, floating = 2.5f, parallax = 3;
        [Range(0, 0.05f)] public float breathing = 0.003f;
        [Min(0)] public float impactShake = 1.5f;
    }

    [Serializable]
    public sealed class CutInTypography
    {
        public TMP_FontAsset font;
        [Min(8)] public float fontSize = 34, nameSize = 19;
        public Color color = new Color(1, 0.93f, 0.77f), outlineColor = new Color(0.08f, 0.04f, 0.02f);
        [Range(0, 1)] public float outlineThickness = 0.12f, shadowIntensity = 0.65f;
        public TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft;
        public Vector2 anchor = new Vector2(0.08f, 0.26f), size = new Vector2(740, 180), offset;
        public bool showName = true, showContainer = true, typewriter = true;
        public Sprite containerSprite;
        public Color containerColor = new Color(0.06f, 0.035f, 0.02f, 0.72f);
        [Min(1)] public float charactersPerSecond = 38;
        [Min(0)] public float fadeDuration = 0.22f;
        public Vector2 entranceOffset = new Vector2(35, -8), exitOffset = new Vector2(60, 0);
    }

    [Serializable]
    public sealed class CutInEffects
    {
        [Range(0, 1)] public float dimming = 0.32f;
        public Color dimColor = new Color(0.035f, 0.025f, 0.04f);
        [Min(0)] public float dimFadeIn = 0.35f, dimFadeOut = 0.28f;
        [Tooltip("Optional frozen battlefield snapshot. Off by default; one reusable screen-sized render texture.")]
        public bool backgroundBlur;
        [Range(0, 8)] public float blurIntensity = 2;
        [Range(0, 1)] public float vignette = 0.32f, edgeGlow = 0.18f, trails = 0.13f, particles = 0.55f;
        public Color vignetteColor = new Color(0.025f, 0.015f, 0.04f);
        public bool lightSweep = true, animatedAccents = true, cinematicFlash;
        [Range(0, 1)] public float flashIntensity = 0.08f;
        public ParticleSystem particlePrefab, entranceEffect, exitEffect;
        [Min(0)] public float particleScale = 1;
    }

    [Serializable]
    public sealed class CutInAudio
    {
        public AudioClip entranceSound, exitSound;
        [Range(0, 1)] public float entranceVolume = 0.45f, exitVolume = 0.4f, voiceVolume = 1;
        [Range(0, 0.25f)] public float pitchVariation = 0.04f;
        public bool duckMusic = true;
        [Range(0, 1)] public float ducking = 0.35f;
        [Min(0)] public float recovery = 0.3f;
    }

    [CreateAssetMenu(menuName = "TCG/Character Cut-in/Global Defaults")]
    public sealed class CutInDefaults : ScriptableObject
    {
        public CutInPlayback playback = CutInPlayback.Normal;
        public Vector2 referenceResolution = new Vector2(1920, 1080);
        [Range(0, 32760)] public int sortingOrder = 30000;
        public CutInTiming timing = new CutInTiming();
        public CutInMotion motion = new CutInMotion();
        public CutInTypography text = new CutInTypography();
        public CutInEffects effects = new CutInEffects();
        public CutInAudio audio = new CutInAudio();
    }
}
