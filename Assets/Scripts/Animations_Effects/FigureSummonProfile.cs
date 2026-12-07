using UnityEngine;

namespace TCG
{
    [CreateAssetMenu(menuName = "TCG/Figure Summon Profile")]
    public sealed class FigureSummonProfile : ScriptableObject
    {
        internal const int MaxDustParticles = 48;
        public enum Pattern { Petals, Blades, Roots, Facets }

        [System.Serializable]
        public struct Family
        {
            [Tooltip("Wählt die Geometrie der Gravur und der aufsteigenden Lichtstreben.")]
            public Pattern pattern;
            [Tooltip("Wappenmaske für die vier Marken am Siegelrand.")]
            public Texture2D emblem;
            [Tooltip("Grundfarbe für Gravur, Materialisierung und die leichte Färbung des Staubs.")]
            public Color ink;
            [Tooltip("Farbe der metallischen Akzente und der Druckwelle.")]
            public Color metal;
            [Range(0.25f, 2f), Tooltip("Helligkeit der Lichteffekte dieser Figurenfamilie.")]
            public float intensity;
            [Range(0.6f, 1.4f), Tooltip("Multiplikator auf den aus der Figur bestimmten Siegelradius.")]
            public float sealSize;
            [Range(-90f, 90f), Tooltip("Drehwinkel der Gravur beim Aufbau in Grad.")]
            public float rotationDegrees;
        }

        [Header("Beschwörungsritual")]
        [Tooltip("Shader für Siegel, Lichtstreben und Bodenakzente.")]
        public Shader sealShader;
        [Tooltip("Shader für die Modellfreilegung von unten nach oben.")]
        public Shader effigyShader;
        [Min(0.12f), Tooltip("Dauer der ursprünglichen Siegelchoreografie in Sekunden. Bestimmt auch den Zeitpunkt der Modellfreilegung.")]
        public float duration = 0.82f;
        [Tooltip("Halbmesser des Siegels in Brett-Welteinheiten, vor dem Familienfaktor.")]
        public Vector2 radiusLimits = new Vector2(50f, 83f);

        [Header("Camera Shake")]
        [Tooltip("Aktiviert den Kameraimpuls bei der Materialisierung.")]
        public bool shakeEnabled = true;
        [Range(0f, 0.5f), Tooltip("Wartezeit nach der Materialisierung bis zum Kameraimpuls in Sekunden.")]
        public float shakeDelay;
        [Range(0f, 1f), Tooltip("Dauer des abklingenden Kameraimpulses in Sekunden.")]
        public float shakeDuration = 0.65f;
        [Range(0f, 24f), Tooltip("Maximaler anfänglicher Versatz der Spielfeld-Canvases in lokalen Einheiten.")]
        public float impactShake = 6.5f;
        [Range(2f, 24f), Tooltip("Schwingungen pro Sekunde. Kleinere Werte wirken schwerer und ruhiger.")]
        public float shakeFrequency = 10f;
        [Tooltip("Stärke der Kamerabewegung über ihre normierte Dauer. Die letzte Bewegung klingt immer auf null ab.")]
        public AnimationCurve shakeFalloff = new AnimationCurve(
            new Keyframe(0f, 1f, 0f, -2.8f), new Keyframe(0.42f, 0.20f, -0.75f, -0.75f),
            new Keyframe(1f, 0f, 0f, 0f));

        [Header("Bodenstaub")]
        [Tooltip("Aktiviert aufgewirbelten Staub um die Figur.")]
        public bool dustEnabled = true;
        [Range(0f, 0.5f), Tooltip("Wartezeit nach der Materialisierung bis zum ersten Staubpartikel in Sekunden.")]
        public float dustDelay = 0.015f;
        [Range(0f, 0.5f), Tooltip("Zeitspanne in Sekunden, über die die Partikel nacheinander entstehen.")]
        public float dustEmissionDuration = 0.11f;
        [Range(0, MaxDustParticles), Tooltip("Gesamtzahl der Partikel über die Emissionsdauer.")]
        public int dustCount = 24;
        [Range(0.05f, 1f), Tooltip("Maximale Lebensdauer einzelner Partikel in Sekunden. Manche verblassen etwas früher.")]
        public float dustLifetime = 0.43f;
        [Range(0.01f, 0.2f), Tooltip("Typischer Partikelradius als Anteil des Siegelradius.")]
        public float dustSize = 0.082f;
        [Range(0f, 2f), Tooltip("Anfängliche radiale Geschwindigkeit in Siegelradien pro Sekunde.")]
        public float dustSpeed = 1.25f;
        [Range(0f, 1f), Tooltip("Breite der Startzone rund um den Fuß der Figur als Anteil des Siegelradius.")]
        public float dustSpread = 0.48f;
        [Range(0f, 1f), Tooltip("Deckkraft des Staubs vor dem sanften Ausblenden.")]
        public float dustOpacity = 0.55f;

        [Header("Zusätzlicher Impact")]
        [Tooltip("Aktiviert die zusätzliche Lichtkante und den helleren Kern der bestehenden Bodenwelle.")]
        public bool impactEnabled = true;
        [Range(0f, 0.5f), Tooltip("Wartezeit nach der Materialisierung bis zum Lichtimpuls in Sekunden.")]
        public float impactDelay;
        [Range(0f, 0.6f), Tooltip("Dauer des zusätzlichen Lichtimpulses in Sekunden.")]
        public float impactDuration = 0.20f;
        [Range(0f, 1f), Tooltip("Stärke der zusätzlichen Lichtkante und Aufhellung der Bodenwelle.")]
        public float impactIntensity = 0.46f;

        [Header("Figurenfamilien")]
        [Tooltip("Siegel, Farben und Größenfaktor für Heart-Figuren.")]
        public Family heart;
        [Tooltip("Siegel, Farben und Größenfaktor für Spade-Figuren.")]
        public Family spade;
        [Tooltip("Siegel, Farben und Größenfaktor für Club-Figuren.")]
        public Family club;
        [Tooltip("Siegel, Farben und Größenfaktor für Diamond-Figuren.")]
        public Family diamond;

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
