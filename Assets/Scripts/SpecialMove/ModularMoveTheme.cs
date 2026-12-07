using System;
using UnityEngine;

public enum SpecialMoveMode { Custom = 0, Modular = 1 }
// Serialized by number in Unity assets. Append new values without renumbering existing presets.
public enum MovePattern
{
    Projectile = 0, Impact = 1, Beam = 2, Drain = 3, Aura = 4, Explosion = 5, Area = 6,
    Global = 7, Curse = 8, Shield = 9, Pulse = 10, MultiTarget = 11, Transformation = 12, Summon = 13
}
public enum MoveVisualTarget
{
    Caster = 0, CurrentTarget = 1, OwnBase = 2, EnemyBase = 3, OwnFigures = 4, EnemyFigures = 5, BoardCenter = 6
}
public enum MotifMotion { Embers, Crystals, Wisps, Sparks }
public enum PortraitMotion { Still, Drift, PushIn }
public enum MoveCameraEffect { None, FocusIris }
public enum MovePlayback { Full, Reduced, Off }
public enum MoveCueKind { Overlay = 0, ParticlePrefab = 1, CustomAnimation = 2 }
public enum ParticlePath { AtTarget, CasterToTarget, TargetToCaster }

[CreateAssetMenu(menuName = "TCG/Modular Move Theme")]
public sealed class ModularMoveTheme : ScriptableObject
{
    public Sprite sigil;
    [Tooltip("Transparent particle texture drawn behind the sigil.")]
    public Texture2D flare;
    public Color primary = new Color(0.91f, 0.71f, 0.36f);
    public Color secondary = new Color(1f, 0.94f, 0.76f);
    public MotifMotion motion = MotifMotion.Sparks;
}

[Serializable]
public sealed class ModularMoveCue
{
    public MoveCueKind kind;
    [Tooltip("Reads the SpecialAnimations from the referenced Custom move. Its rules and costs are never executed.")]
    public SpecialMove customAnimation;
    [Tooltip("Assign the effect prefab root, including all its child particle systems.")]
    public GameObject particlePrefab;
    public ParticlePath particlePath;
    [Tooltip("Point the prefab's forward axis along the projectile path. Prefab Euler is an additional rotation.")]
    public bool faceTravel;
    [Min(0.01f)] public float prefabScale = 35;
    public Vector3 prefabEuler = new Vector3(-90, 0, 0);
    public Vector3 prefabOffset;
    public SoundProfile cueSound;
    public MovePattern pattern = MovePattern.Impact;
    public MoveVisualTarget target = MoveVisualTarget.EnemyBase;
    [Tooltip("Optional artwork materialized by Summon or Transformation.")]
    public Sprite apparition;
    [Tooltip("Optional filter on Own Figures and Enemy Figures. None includes every occupied suit.")]
    public CardSign sign;
    [Tooltip("Leave empty to inherit the move's theme.")]
    public ModularMoveTheme themeOverride;
    public bool overrideColors;
    public Color primary = Color.white;
    public Color secondary = Color.white;
    [Min(0)] public float delay;
    [Min(0.05f)] public float duration = 0.38f;
    [Range(0.2f, 3f)] public float scale = 1;
    [Range(0, 2)] public float intensity = 1;
    [Range(0, 1)] public float opacity = 1;
    [Range(0, 24)] public int particles = 10;
    public bool playImpactSound = true;

    public float Delay => Mathf.Max(0, delay);
    public float Duration => Mathf.Max(0.05f, duration);
    public float Contact => (kind == MoveCueKind.ParticlePrefab ? particlePath != ParticlePath.AtTarget :
        pattern == MovePattern.Projectile || pattern == MovePattern.Drain) ? 0.78f : 0.12f;
}

public enum IntroMoveStart { AfterIntro = 0, DuringIntro = 1 }

[Serializable]
public class FigureIntroSettings
{
    public ModularMoveTheme theme;
    public bool cinematicIntroduction = true;
    [Min(0.05f)] public float introDuration = 0.85f;
    [Header("Field-focused cinematic introduction")]
    [Range(0,0.12f)] public float cameraPush = 0.055f;
    [Range(0,0.65f)] public float edgeShade = 0.36f;
    [Range(0,0.5f)] public float edgeColorStrength = 0.19f;
    [Range(0,10f)] public float focusLight = 2.4f;
    [Min(0.05f)] public float outroDuration = 0.35f;
    public bool showMoveTitle = true;
    [Tooltip("Optional replacement for the default fly-in whoosh. Plays once as the intro opens.")]
    public SoundProfile flyInSound;
    public IntroMoveStart moveStart = IntroMoveStart.AfterIntro;
    [Range(0, 100), CustomInspector.ShowIf(nameof(StartsDuringIntro)),
     Tooltip("Percentage of the field introduction elapsed when the move starts. Atmosphere continues seamlessly.")]
    public float startAtPercent = 50;
    [Min(0), CustomInspector.ShowIfNot(nameof(StartsDuringIntro)), Tooltip("Optional pause after field focus, before the move starts; normally zero.")]
    public float delayAfterIntro;
    [Tooltip("Skip this intro when another move calls it, including move sequences and selection callbacks.")]
    public bool skipWhenLinked;
    [HideInInspector] public PortraitMotion portraitAnimation = PortraitMotion.Drift;
    public MoveCameraEffect cameraEffect = MoveCameraEffect.FocusIris;
    public bool StartsDuringIntro() => moveStart == IntroMoveStart.DuringIntro;
    public float MoveStartTime(float duration) => StartsDuringIntro()
        ? duration * (Mathf.Clamp(startAtPercent, 0, 100) / 100f)
        : duration + Mathf.Max(0, delayAfterIntro);
    public SoundProfile FlyInProfile => flyInSound ? flyInSound : Resources.Load<SoundProfile>("SpecialMoveIntroWhoosh");
#if UNITY_EDITOR
    [Tooltip("Figure model used by the editor preview. Live casts focus the actual field figure.")]
    public Figure previewFigure;
#endif
}

[Serializable]
public sealed class CustomFigureIntro : FigureIntroSettings
{
    [HideInInspector, Tooltip("Legacy setting. Field introductions require a source figure; no portrait fallback.")]
    public bool showWithoutFigure;
}

[Serializable]
public sealed class ModularPresentation : FigureIntroSettings
{
    public SoundProfile activationSound;
    public SoundProfile impactSound;
    [Range(0, 12)] public float screenShake = 2f;
    public ModularMoveCue[] sequence = { new ModularMoveCue() };
}
