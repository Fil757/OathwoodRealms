using UnityEngine;

namespace TCG
{
    [CreateAssetMenu(menuName = "Oathwood/Cinematics/Essence Heist")]
    public sealed class EssenceHeistProfile : ScriptableObject
    {
        [Tooltip("Only this figure uses the replacement presentation. Empty allows any figure.")]
        public string figureId = "F0007";
        [Header("Timeline (seconds)")]
        [Min(0.05f)] public float anticipation = 0.26f;
        [Min(0.05f)] public float cast = 0.28f;
        [Min(0.05f)] public float siphon = 1.2f;
        [Min(0.05f)] public float weave = 0.6f;
        [Min(0.02f)] public float compression = 0.18f;
        [Min(0f)] public float hitHold = 0.06f;
        [Min(0.1f)] public float recovery = 1.1f;
        [Header("Motion relative to the figure's rendered size")]
        [Range(0f, 1f)] public float motion = 0.32f;
        [Range(0f, 30f)] public float lean = 18f;
        [Range(0f, 0.2f)] public float squash = 0.055f;
        [Header("Energy")]
        public Color energy = new Color(0.34f, 0.88f, 0.58f, 1f);
        public Color gold = new Color(1f, 0.68f, 0.22f, 1f);
        public Color core = new Color(1f, 0.96f, 0.71f, 1f);
        [Range(0.25f, 2f)] public float effectScale = 1f;
        [Range(0f, 2f)] public float brightness = 0.85f;
        [Range(8, 48)] public int motes = 24;
        public Material energyMaterial;
        [Header("Camera (zero disables)")]
        [Range(0f, 0.12f)] public float cameraPush = 0.045f;
        [Range(0f, 0.02f)] public float cameraShake = 0.003f;
        [Header("Optional existing audio")]
        public SoundProfile gatherSound;
        public SoundProfile impactSound;
        public float CastAt => Mathf.Max(0.05f, anticipation);
        public float SiphonAt => CastAt + Mathf.Max(0.05f, cast);
        public float WeaveAt => SiphonAt + Mathf.Max(0.05f, siphon);
        public float CompressAt => WeaveAt + Mathf.Max(0.05f, weave);
        public float ImpactAt => CompressAt + Mathf.Max(0.02f, compression);
        public float ReleaseAt => ImpactAt + Mathf.Max(0, hitHold);
        public float Duration => ReleaseAt + Mathf.Max(0.1f, recovery);
    }
}
