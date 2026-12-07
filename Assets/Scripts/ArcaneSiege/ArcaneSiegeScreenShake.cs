using System.Collections.Generic;
using UnityEngine;

/// <summary>Siege-owned camera and HUD motion. World canvases move through their camera;
/// screen canvases need explicit content offsets because Unity drives their root transform.</summary>
public sealed class ArcaneSiegeScreenShake
{
    struct CameraPose
    {
        public Camera camera;
        public Quaternion before, written;
        public bool applied;
    }
    struct HudPose
    {
        public Transform target;
        public Canvas canvas;
        public Vector3 before, written;
        public bool applied;
    }
    readonly List<CameraPose> cameras = new();
    readonly List<HudPose> hud = new();
    public Vector2 Offset { get; private set; }
    public float Strength { get; private set; }

    public void Capture(Canvas siegeCanvas)
    {
        Restore(); cameras.Clear(); hud.Clear();
        foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (camera.gameObject.scene.IsValid() && camera.cameraType == CameraType.Game && !camera.targetTexture)
                cameras.Add(new CameraPose { camera = camera });
        foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!canvas.isRootCanvas || canvas == siegeCanvas || canvas.renderMode == RenderMode.WorldSpace) continue;
            // Shift content, never the Unity-driven Canvas root, and never its child cameras.
            foreach (Transform child in canvas.transform)
                if (!child.GetComponentInChildren<Camera>(true)) hud.Add(new HudPose { target = child, canvas = canvas });
        }
    }

    public void Apply(ArcaneSiegeConfig cfg, float time, float power, float referenceScale)
    {
        Restore();
        float fire = time - cfg.FireTime, hit = time - cfg.ImpactTime, final = time - cfg.ExplosionTime;
        float tail = time - (cfg.ImpactTime + cfg.impact);
        float strength = 0;
        if (fire < 0) strength = cfg.chargeCameraShake * Mathf.Pow(Mathf.Clamp01(time / cfg.FireTime), 3);
        else
        {
            strength = cfg.sustainedCameraShake * (hit < 0 ? .45f : 1);
            strength *= .8f + .2f * Mathf.Sin(time * cfg.shakePulseFrequency * Mathf.PI * 2);
            strength += Impulse(fire, cfg.dischargeShakeDuration) * cfg.dischargeShake;
            if (hit >= 0) strength += Impulse(hit, cfg.shakeDuration) * cfg.cameraShake;
            if (final >= 0) strength += Impulse(final, cfg.finalShakeDuration) * cfg.finalShake;
            if (tail >= 0)
                strength = cfg.sustainedCameraShake * cfg.aftershockIntensity * Mathf.Exp(-tail * 4) *
                    Mathf.Clamp01(1 - tail / Mathf.Max(.01f, cfg.aftermath));
        }
        Strength = strength * power;
        float phase = time * cfg.shakeFrequency * Mathf.PI * 2;
        // Continuous, mixed frequencies: no reset-to-zero gaps between little coroutines.
        Vector2 wave = new Vector2(
            Mathf.Sin(phase) * .68f + Mathf.Sin(phase * .43f + 1.1f) * .32f,
            Mathf.Cos(phase * .79f + .4f) * .65f + Mathf.Sin(phase * .31f) * .35f);
        Offset = Vector2.Scale(wave, cfg.shakeAxes) * Strength;
        for (int i = 0; i < cameras.Count; i++)
        {
            var pose = cameras[i];
            if (!pose.camera || !pose.camera.isActiveAndEnabled) continue;
            var transform = pose.camera.transform;
            pose.before = transform.localRotation;
            float degrees = cfg.cameraShakeRotation / 30f;
            // Positive screen X corresponds to negative camera yaw.
            pose.written = pose.before * Quaternion.Euler(Offset.y * degrees, -Offset.x * degrees, wave.x * Strength * cfg.cameraShakeRoll / 30f);
            pose.applied = true; transform.localRotation = pose.written; cameras[i] = pose;
        }
        for (int i = 0; i < hud.Count; i++)
        {
            var pose = hud[i];
            if (!pose.target || !pose.canvas || !pose.target.gameObject.activeInHierarchy) continue;
            var parent = pose.target.parent as RectTransform;
            if (!parent) continue;
            Camera camera = pose.canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : pose.canvas.worldCamera;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, pose.target.position);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, camera, out var from);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen + Offset * referenceScale * cfg.uiShakeMultiplier, camera, out var to);
            pose.before = pose.target.localPosition;
            pose.written = pose.before + (Vector3)(to - from);
            pose.applied = true; pose.target.localPosition = pose.written; hud[i] = pose;
        }
    }

    static float Impulse(float age, float duration)
    {
        float u = Mathf.Clamp01(age / Mathf.Max(.01f, duration));
        return (1 - u) * (1 - u);
    }

    public void Restore()
    {
        for (int i = 0; i < cameras.Count; i++)
        {
            var pose = cameras[i];
            if (pose.applied && pose.camera && pose.camera.transform.localRotation == pose.written)
                pose.camera.transform.localRotation = pose.before;
            pose.applied = false; cameras[i] = pose;
        }
        for (int i = 0; i < hud.Count; i++)
        {
            var pose = hud[i];
            if (pose.applied && pose.target && (pose.target.localPosition - pose.written).sqrMagnitude < .000001f)
                pose.target.localPosition = pose.before;
            pose.applied = false; hud[i] = pose;
        }
        Offset = Vector2.zero; Strength = 0;
    }
}
