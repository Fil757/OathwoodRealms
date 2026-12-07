using UnityEngine;
using System.Collections;

public class CameraShake : MonoBehaviour
{
    public static CameraShake current;

    [Header("UI/Canvas, die gemeinsam 'als Kamera' wackeln")]
    [SerializeField] RectTransform[] targetCanvases; // mehrere Canvases im Inspector zuweisen

    [System.Serializable]
    public struct ExtraFollower
    {
        public Transform target;      // Beliebiges Objekt
        [Range(0f, 2f)] public float intensity; // 1 = identisch zu Canvas, 0.5 = halb so stark
        public bool invert;           // Richtung umkehren (selten nötig, aber praktisch)
        public Vector2 axisMask;      // (1,1)=beide Achsen, (1,0)=nur X, (0,1)=nur Y
    }

    [Header("Objekte, die synchron zum Canvas-Offset wackeln")]
    [SerializeField] ExtraFollower[] extraObjects;

    [Header("Trefferimpuls")]
    [Min(0f)] public float impactDuration = 0.19f;
    [Min(0f)] public float impactMagnitude = 9f;

    private Coroutine activeShake;
    private bool presentationOnly;
    private TCG.FigureSummonRitual summonOwner;
    private int impulseIndex;
    private bool duelImpulse;
    private Camera duelCamera;
    private Quaternion beforeDuelRotation, writtenDuelRotation;
    private Vector3 beforeDuelPosition, writtenDuelPosition;
    private bool hasCameraOffset;
    private OffsetState[] canvasOffsets;
    private OffsetState[] followerOffsets;

    // A layout or intro can move a target while a shake is active. Remove our old
    // offset only if that target still has the position we wrote last frame.
    private struct OffsetState
    {
        private Vector3 lastPosition;
        private Vector3 applied;

        public void Set(Transform target, Vector3 offset)
        {
            if (!target) return;
            Vector3 origin = target.localPosition;
            if (origin == lastPosition) origin -= applied;
            lastPosition = origin + offset;
            target.localPosition = lastPosition;
            applied = offset;
        }
    }

    private void Awake() => current = this;

    public void TriggerShake() => Shake(impactDuration, impactMagnitude);

    public void Shake(float duration, float magnitude) => BeginShake(duration, magnitude, false);

    public void ShakePresentation(float duration, float magnitude)
    {
        if (activeShake == null || presentationOnly) BeginShake(duration, magnitude, true);
    }

    public void StopPresentationShake()
    {
        if (presentationOnly && !duelImpulse && !summonOwner) StopShake();
    }

    internal void ShakeSummon(TCG.FigureSummonRitual owner, float duration, float magnitude,
        float frequency, AnimationCurve falloff)
    {
        if (ArcaneSiegeController.IsBusy || (activeShake != null && !summonOwner)) return;
        BeginShake(duration, magnitude, true, owner, frequency, falloff);
    }

    internal void StopSummonShake(TCG.FigureSummonRitual owner)
    {
        if (ReferenceEquals(summonOwner, owner)) StopShake();
    }

    private void BeginShake(float duration, float magnitude, bool presentation,
        TCG.FigureSummonRitual owner = null, float frequency = 0f, AnimationCurve falloff = null)
    {
        if (!isActiveAndEnabled || duration <= 0f || magnitude <= 0f) return;
        StopShake();
        int canvases = targetCanvases?.Length ?? 0;
        int followers = extraObjects?.Length ?? 0;
        if (canvases + followers == 0) return;
        if (canvasOffsets == null || canvasOffsets.Length != canvases) canvasOffsets = new OffsetState[canvases];
        if (followerOffsets == null || followerOffsets.Length != followers) followerOffsets = new OffsetState[followers];
        presentationOnly = presentation;
        summonOwner = owner;
        activeShake = StartCoroutine(DoShake(duration, magnitude, frequency, falloff, owner != null));
    }

    internal void ShakeDuel(Camera camera, Vector3 contact, Vector3 direction, TCG.FigureDuelSettings.CameraImpulse profile, float gain)
    {
        if (!isActiveAndEnabled || !camera || !camera.isActiveAndEnabled || ArcaneSiegeController.IsBusy ||
            !profile.enabled || profile.intensity <= 0f || profile.duration <= 0f || (activeShake != null && !presentationOnly))
            return;

        StopShake();
        Vector2 forward = camera.WorldToViewportPoint(contact + direction) - camera.WorldToViewportPoint(contact);
        forward.x *= camera.aspect;
        forward = forward.sqrMagnitude > 0.00000001f ? forward.normalized : Vector2.up;
        Vector2 across = new Vector2(-forward.y, forward.x);
        Vector2 screenAxis = Vector2.Lerp(across, forward, Mathf.Clamp01(profile.directionalShake)).normalized;
        duelCamera = camera;
        duelImpulse = presentationOnly = true;
        activeShake = StartCoroutine(DuelShake(profile, screenAxis, gain));
    }

    internal void StopDuelShake()
    {
        if (duelImpulse) StopShake();
    }

    private IEnumerator DuelShake(TCG.FigureDuelSettings.CameraImpulse profile, Vector2 axis, float gain)
    {
        // Unscaled, additive changes to the board camera. Higher-priority scene shakes still preempt this cue.
        Vector2 cross = new Vector2(-axis.y, axis.x);
        for (float age = 0f; age < profile.duration; age += Time.unscaledDeltaTime)
        {
            if (!duelCamera || !duelCamera.isActiveAndEnabled || ArcaneSiegeController.IsBusy) break;
            float t = Mathf.Clamp01(age / profile.duration);
            float falloff = profile.falloff == null ? (1f - t) * (1f - t) : Mathf.Clamp01(profile.falloff.Evaluate(t));
            float phase = age * profile.frequency * (Mathf.PI * 2f);
            float x = Mathf.Cos(phase) * 0.78f + Mathf.Cos(phase * 0.53f) * 0.22f;
            float y = Mathf.Sin(phase * 0.78f) * 0.40f;
            Vector2 offset = (axis * x + cross * y) * (Mathf.Min(32f, profile.intensity * gain) * falloff);
            float roll = Mathf.Sin(phase + 0.7f) * Mathf.Min(3f, profile.rollDegrees * gain) * falloff;
            ApplyDuelCameraOffset(offset, roll);
            yield return null;
        }
        RestoreDuelCamera();
        duelCamera = null;
        duelImpulse = false;
        activeShake = null;
    }

    private void ApplyDuelCameraOffset(Vector2 offset, float roll)
    {
        RestoreDuelCamera();
        Transform pose = duelCamera.transform;
        beforeDuelRotation = pose.localRotation;
        beforeDuelPosition = pose.localPosition;
        if (duelCamera.orthographic)
        {
            Vector3 shift = pose.TransformDirection(new Vector3(-offset.x, -offset.y) * (duelCamera.orthographicSize / 540f));
            pose.position += shift;
            roll = Mathf.Clamp(roll, -3f, 3f);
            pose.localRotation *= Quaternion.Euler(0f, 0f, roll);
        }
        else
        {
            float anglePerPixel = Mathf.Tan(duelCamera.fieldOfView * Mathf.Deg2Rad * 0.5f) * Mathf.Rad2Deg / 540f;
            pose.localRotation *= Quaternion.Euler(offset.y * anglePerPixel, -offset.x * anglePerPixel, roll);
        }
        writtenDuelRotation = pose.localRotation;
        writtenDuelPosition = pose.localPosition;
        hasCameraOffset = true;
    }

    private void RestoreDuelCamera()
    {
        if (!hasCameraOffset) return;
        hasCameraOffset = false;
        if (!duelCamera) return;
        var pose = duelCamera.transform;
        if (pose.localRotation == writtenDuelRotation) pose.localRotation = beforeDuelRotation;
        if (pose.localPosition == writtenDuelPosition) pose.localPosition = beforeDuelPosition;
    }

    private void OnDisable() => StopShake();

    private void StopShake()
    {
        if (activeShake == null) return;
        StopCoroutine(activeShake);
        activeShake = null;
        summonOwner = null;
        if (duelImpulse)
        {
            RestoreDuelCamera();
            duelImpulse = false;
            duelCamera = null;
        }
        else SetOffset(Vector3.zero);
    }

    private IEnumerator DoShake(float duration, float magnitude, float frequency, AnimationCurve falloff, bool summon)
    {
        float angle = (impulseIndex++ % 16) * 2.4f;
        Vector2 forward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        Vector2 across = new Vector2(-forward.y, forward.x);
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            if (summon && ArcaneSiegeController.IsBusy) break;
            float t = elapsed / duration;
            float remaining = 1f - t;
            float strength = remaining * remaining;
            float x = Mathf.Cos(elapsed * 75f);
            float y = 0.48f * Mathf.Sin(elapsed * 96f);
            if (summon)
            {
                float phase = elapsed * frequency * (2f * Mathf.PI);
                x = 0.78f * Mathf.Cos(phase) + 0.22f * Mathf.Cos(phase * 0.57f);
                y = 0.42f * Mathf.Sin(phase * 0.81f);
                if (falloff != null)
                    strength = Mathf.Clamp01(falloff.Evaluate(t)) * Mathf.SmoothStep(0f, 1f, remaining / 0.15f);
            }
            SetOffset((forward * x + across * y) * (magnitude * strength));
            yield return null;
        }
        SetOffset(Vector3.zero);
        summonOwner = null;
        activeShake = null;
    }

    private void SetOffset(Vector3 offset)
    {
        for (int i = 0; i < canvasOffsets.Length; i++)
            canvasOffsets[i].Set(targetCanvases[i], offset);
        for (int i = 0; i < followerOffsets.Length; i++)
        {
            var follower = extraObjects[i];
            float gain = follower.intensity <= 0f ? 1f : follower.intensity;
            Vector2 filtered = Vector2.Scale(offset, follower.axisMask);
            followerOffsets[i].Set(follower.target, filtered * (follower.invert ? -gain : gain));
        }
    }
}
