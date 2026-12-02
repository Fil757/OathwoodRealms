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
    private int impulseIndex;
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
        if (presentationOnly) StopShake();
    }

    private void BeginShake(float duration, float magnitude, bool presentation)
    {
        if (!isActiveAndEnabled || duration <= 0f || magnitude <= 0f) return;
        StopShake();
        int canvases = targetCanvases?.Length ?? 0;
        int followers = extraObjects?.Length ?? 0;
        if (canvases + followers == 0) return;
        if (canvasOffsets == null || canvasOffsets.Length != canvases) canvasOffsets = new OffsetState[canvases];
        if (followerOffsets == null || followerOffsets.Length != followers) followerOffsets = new OffsetState[followers];
        presentationOnly = presentation;
        activeShake = StartCoroutine(DoShake(duration, magnitude));
    }

    private void OnDisable() => StopShake();

    private void StopShake()
    {
        if (activeShake == null) return;
        StopCoroutine(activeShake);
        activeShake = null;
        SetOffset(Vector3.zero);
    }

    private IEnumerator DoShake(float duration, float magnitude)
    {
        float angle = (impulseIndex++ % 16) * 2.4f;
        Vector2 forward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        Vector2 across = new Vector2(-forward.y, forward.x);
        for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            float remaining = 1f - elapsed / duration;
            Vector2 wave = forward * Mathf.Cos(elapsed * 75f) + across * (0.48f * Mathf.Sin(elapsed * 96f));
            SetOffset(wave * (magnitude * remaining * remaining));
            yield return null;
        }
        SetOffset(Vector3.zero);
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
