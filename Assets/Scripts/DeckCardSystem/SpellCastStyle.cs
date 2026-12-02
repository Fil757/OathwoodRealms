using UnityEngine;

namespace TCG
{
    [CreateAssetMenu(menuName = "TCG/Spell Cast Style", fileName = "Spell Cast Style")]
    public sealed class SpellCastStyle : ScriptableObject
    {
        [ColorUsage(false)] public Color auraColor = new Color(0.56f, 0.30f, 1f);
        [Min(0f), Tooltip("1 entspricht der Feldkarten-Aura. 0 blendet die Aura aus.")]
        public float auraScale = 1f;
        public AudioClip castSound;
        [Range(0f, 1f)] public float volume = 0.4f;

        private Texture2D ramp;
        private Color rampColor;

        internal void Play(Transform center)
        {
            var particles = ParticleController.Instance;
            if (particles && auraScale > 0f)
                particles.PlayCentralFieldEffect(particles.spellAuraParticleIndex, center, auraScale,
                    GetColorRamp(), particles.spellAuraVerticalOffset);
            if (castSound && volume > 0f)
                AudioManager.Instance?.PlaySFX2D(castSound, volume);
        }

        private Texture2D GetColorRamp()
        {
            if (ramp && rampColor == auraColor) return ramp;

            // BlueAuraField's shader samples a horizontal LUT with a narrow bright rim
            // and a long falloff. Keep that shape when replacing its blue palette.
            const int width = 256;
            if (!ramp)
            {
                ramp = new Texture2D(width, 1, TextureFormat.RGBA32, false)
                {
                    name = name + " Aura Ramp", hideFlags = HideFlags.HideAndDontSave,
                    wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
                };
            }
            var pixels = new Color32[width];
            Color tint = new Color(auraColor.r, auraColor.g, auraColor.b);
            Color shadow = Color.Lerp(Color.black, tint, 0.07f);
            pixels[0] = shadow;
            for (int i = 1; i < width; i++)
                pixels[i] = i <= 88 ? Color.Lerp(Color.white, tint, Mathf.InverseLerp(1, 88, i))
                                    : Color.Lerp(tint, shadow, Mathf.InverseLerp(88, width - 1, i));
            ramp.SetPixels32(pixels);
            ramp.Apply(false);
            rampColor = auraColor;
            return ramp;
        }

        private void OnDisable()
        {
            if (!ramp) return;
            if (Application.isPlaying) Destroy(ramp);
            else DestroyImmediate(ramp);
            ramp = null;
        }
    }
}
