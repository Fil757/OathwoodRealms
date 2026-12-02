using UnityEngine;

namespace TCG
{
    [CreateAssetMenu(menuName = "TCG/Figure Summon Profile")]
    public sealed class FigureSummonProfile : ScriptableObject
    {
        public enum Pattern { Petals, Blades, Roots, Facets }

        [System.Serializable]
        public struct Family
        {
            public Pattern pattern;
            public Texture2D emblem;
            public Color ink;
            public Color metal;
            [Range(0.25f, 2f)] public float intensity;
            [Range(0.6f, 1.4f)] public float sealSize;
            [Range(-90f, 90f)] public float rotationDegrees;
        }

        public Shader sealShader;
        public Shader effigyShader;
        [Min(0.12f)] public float duration = 0.82f;
        [Tooltip("Halbmesser des Siegels in Brett-Welteinheiten, vor dem Familienfaktor.")]
        public Vector2 radiusLimits = new Vector2(50f, 83f);
        [Min(0f)] public float impactShake = 6.5f;
        public Family heart, spade, club, diamond;

        internal bool TryGetFamily(string sign, out Family family)
        {
            switch (sign)
            {
                case "Heart": family = heart; break;
                case "Spade": family = spade; break;
                case "Club": family = club; break;
                case "Diamond": family = diamond; break;
                default: family = default; return false;
            }
            return true;
        }
    }
}
