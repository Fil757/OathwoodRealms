using UnityEngine;

[CreateAssetMenu(menuName = "Oathwood/Arcane Siege", fileName = "ArcaneSiegeConfig")]
public sealed class ArcaneSiegeConfig : ScriptableObject
{
    [Header("Rules — player mana, never creature mana")]
    [Min(1)] public int minimumMana = 1;
    [Min(0)] public float damageMultiplier = 1;
    [Min(1)] public int maximumAttacksPerTurn = 1;
    [Header("Phases (seconds)")]
    [Min(.01f)] public float convergence = 1.8f;
    [Min(.01f)] public float maximumCharge = .3f;
    [Min(.01f)] public float discharge = .2f;
    [Min(.01f)] public float impact = 1.7f;
    [Min(.01f)] public float aftermath = 1;
    public float FireTime => Mathf.Max(.01f, convergence) + Mathf.Max(.01f, maximumCharge);
    public float ImpactTime => FireTime + Mathf.Max(.01f, discharge);
    public float TotalTime => ImpactTime + Mathf.Max(.01f, impact) + Mathf.Max(.01f, aftermath);
    [Header("Mana scaling — clamped before and after the curve")]
    [Min(1)] public float referenceMana = 50;
    public AnimationCurve manaIntensity = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public Vector2 intensityBounds = new Vector2(.28f, 1.35f);
    public AnimationCurve chargeCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public AnimationCurve travelCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    public AnimationCurve decayCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);
    [Header("Palette")]
    public Color p1Color = new Color(.2f, .85f, 1);
    public Color p2Color = new Color(1, .2f, .43f);
    public Color coreColor = new Color(1, .96f, .79f);
    [Header("Geometry (1920 x 1080 reference pixels)")]
    [Min(1)] public float readyRadius = 61;
    [Min(1)] public float runeRadius = 240;
    [Min(1)] public float coreRadius = 145;
    [Tooltip("Half-width of the turbulent beam envelope. Previous profile: 34; new default: 170 (5x).")]
    [Min(1)] public float beamWidth = 170;
    [Min(1)] public float impactRadius = 520;
    [Range(8, 120)] public int particleCount = 64;
    [Range(0, 3)] public float particleIntensity = 1;
    [Min(0)] public float particleSize = 1;
    [Range(1, 6)] public int lightningCount = 4;
    [Range(1, 5)] public int shockwaves = 3;
    public float rotationSpeed = 24;
    public float chargeRotationMultiplier = 5;
    public float pulseFrequency = 1.1f;
    [Range(1, 2)] public float hoverIntensity = 1.35f;
    [Min(.01f)] public float readyFadeDuration = .3f;
    public Vector2 sourceOffset, targetOffset;
    [Header("Screen atmosphere and impulse")]
    [Range(0, .8f)] public float screenDim = .28f;
    [Range(0, .6f)] public float impactFlash = .18f;
    [Range(0, 100)] public float cameraShake = 36;
    [Min(0)] public float shakeDuration = .28f;
    [Range(0, 20)] public float chargeVibration = 7;
    [Header("Plasma and convergence")]
    public Material plasmaMaterial;
    [Range(.2f, 4)] public float emission = 1.7f;
    [Min(0)] public float muzzleDistance = 205;
    [Min(1)] public float gatheringRadius = 850;
    [Range(4, 24)] public int energyStreams = 12;
    [Min(0)] public float streamWidth = 9;
    [Range(0, 2)] public float streamTwist = .7f;
    [Range(2, 6)] public int runeCount = 4;
    [Range(.2f, 1)] public float runePerspective = .6f;
    [Min(0)] public float runeThickness = 2.5f;
    [Range(0, 1)] public float compression = .3f;
    [Min(.1f)] public float pulseSpeed = 4;
    [Range(0, .4f)] public float pulseStrength = .12f;
    [Range(0, 2)] public float turbulence = 1;
    [Min(0)] public float lightningReach = 420;
    [Min(0)] public float lightningWidth = 2.5f;
    [Header("Sustained beam and final detonation")]
    [Tooltip("Last portion of Impact: final explosion. Default 3.5–4.0 seconds.")]
    [Min(.01f)] public float finalExplosionDuration = .5f;
    public float ExplosionTime => ImpactTime + Mathf.Max(0, impact - finalExplosionDuration);
    [Min(.01f)] public float beamArrival = .085f;
    [Range(.1f, 1)] public float beamCoreFraction = .35f;
    [Range(1, 8)] public int spiralStrands = 4;
    [Min(0)] public float spiralSpeed = 22;
    [Min(0)] public float muzzleWaveRadius = 720;
    [Min(.01f)] public float muzzleWaveDuration = .45f;
    [Min(.01f)] public float shockwaveDuration = .5f;
    [Min(.01f)] public float shockwaveStagger = .075f;
    [Min(0)] public float debrisSpeed = 650;
    [Min(0)] public float debrisLength = 42;
    [Range(0, 1)] public float edgeFlash = .42f;
    [Min(.01f)] public float flashDuration = .13f;
    [Header("Base recoil and camera impulses")]
    [Min(0)] public float recoilDistance = 100;
    [Min(0)] public float recoilAngle = 10;
    [Min(.01f)] public float recoilDuration = .65f;
    [Tooltip("Seconds to full recoil; remaining duration is spring recovery.")]
    [Min(.001f)] public float recoilAttack = .045f;
    [Range(0, 3)] public float recoilOscillations = 1.5f;
    [Min(0)] public float targetShake = 24;
    [Min(0)] public float targetTilt = 9;
    [Range(0, 100)] public float dischargeShake = 32;
    [Range(0, 100)] public float finalShake = 44;
    [Min(.01f)] public float dischargeShakeDuration = .19f;
    [Min(.01f)] public float finalShakeDuration = .33f;
    [Min(0)] public float chargeCameraShake = 3;
    [Tooltip("Continuous screen displacement throughout impact, in 1920x1080 reference pixels.")]
    [Min(0)] public float sustainedCameraShake = 24;
    [Range(1, 60)] public float shakeFrequency = 22;
    [Range(.1f, 20)] public float shakePulseFrequency = 6;
    public Vector2 shakeAxes = Vector2.one;
    [Tooltip("Camera pitch/yaw in degrees at 30 reference pixels of displacement.")]
    [Range(0, 5)] public float cameraShakeRotation = 1.1f;
    [Range(0, 3)] public float cameraShakeRoll = .35f;
    [Range(0, 3)] public float uiShakeMultiplier = 1;
    [Range(0, 1)] public float aftershockIntensity = .45f;
    [Header("Damage number")]
    [Min(12)] public float damageFontSize = 125;
    public Vector2 damageOffset = new Vector2(0, -55);
    [Range(0, 1)] public float damagePositionAlongTarget = .62f;
    [Min(0)] public float damageRise = 85;
    [Min(.01f)] public float damagePopDuration = .18f;
    public Color damageOutlineColor = new Color(.015f, .025f, .06f, 1);
    [Range(0, .5f)] public float damageOutlineWidth = .16f;
    [Min(0)] public float damageTilt = 6;
    [Min(0)] public float damageFinalPop = .25f;
    public AnimationCurve damageScale = new AnimationCurve(new Keyframe(0, .15f), new Keyframe(.6f, 1.4f), new Keyframe(1, 1));
    [Header("Ready banner — Your Turn typography and pop / dip / fly rhythm")]
    public string readyText = "ARCANE SIEGE READY";
    [Tooltip("Clone the actual YOUR TURN text, including font size/material, and read its real motion settings.")]
    public bool useYourTurnTemplate = true;
    [Range(.5f, 2)] public float templateSizeMultiplier = 1;
    public Vector2 templatePositionOffset = Vector2.zero;
    [Min(.1f)] public float templateTimingMultiplier = 1;
    [Min(0)] public float templateExtraHold = .45f;
    [Range(0, 1)] public float bannerFlash = .18f;
    [Min(0)] public float bannerEnergyRadius = 600;
    [Min(.01f)] public float bannerPop = .24f;
    [Min(.01f)] public float bannerHold = .65f;
    [Min(.01f)] public float bannerDip = .12f;
    [Min(.01f)] public float bannerFly = .48f;
    public Vector2 bannerOffset = new Vector2(0, 100);
    public Vector2 bannerFlight = new Vector2(45, 230);
    public float bannerDipDistance = 25;
    public float bannerTilt = 5;
    [Min(12)] public float bannerFontSize = 55;
    public AnimationCurve bannerPopCurve = new AnimationCurve(new Keyframe(0, .05f),
        new Keyframe(.65f, 1.12f), new Keyframe(1, 1));
    [Header("Audio layers (empty clip disables its layer)")]
    public AudioClip readyClip, chargeClip, dischargeClip, impactClip;
    public AudioClip beamClip, finaleClip;
    [Range(0, 1)] public float readyVolume = .8f;
    [Range(.2f, 2)] public float readyPitch = 1;
    [Range(.2f, 2)] public float beamPitch = 1;
    [Range(0, 1)] public float chargeVolume = .65f;
    [Range(0, 1)] public float dischargeVolume = 1;
    [Range(0, 1)] public float impactVolume = .8f;
    [Range(0, 1)] public float beamVolume = .35f;
    [Range(0, 1)] public float finaleVolume = 1;
    public Vector2 chargePitch = new Vector2(.55f, 1.35f);
    [Range(.2f, 2)] public float dischargePitch = .65f;
    [Range(.2f, 2)] public float impactPitch = .8f;
    [Range(.2f, 2)] public float finalePitch = .55f;
    [Range(0, 1)] public float volume = .7f;
    public Vector2 audioIntensity = new Vector2(.35f, 1);

    public float Intensity(int mana)
    {
        float u = Mathf.Clamp01(mana / Mathf.Max(1, referenceMana));
        float shaped = Mathf.Clamp01(manaIntensity == null ? u : manaIntensity.Evaluate(u));
        return Mathf.Lerp(Mathf.Clamp(intensityBounds.x, .1f, 2),
            Mathf.Clamp(intensityBounds.y, Mathf.Clamp(intensityBounds.x, .1f, 2), 2), shaped);
    }
    public Color ColorFor(int side) => side == 0 ? p1Color : p2Color;
    public static float Curve(AnimationCurve curve, float value) =>
        Mathf.Clamp01(curve == null ? value : curve.Evaluate(Mathf.Clamp01(value)));
}
