using System.Collections;
using UnityEngine;

public class ParticleController : MonoBehaviour
{
    public static ParticleController Instance { get; private set; }

    [Tooltip("Liste der Partikelsystem-Vorlagen")]
    public ParticleSystem[] particleEffect;
    [Min(0), Tooltip("Der Aura-Eintrag für Zauberkarten. In der SampleScene verwenden Feldkarten BlueAuraField auf Index 14.")]
    public int spellAuraParticleIndex = 14;
    [Tooltip("Höhenversatz aller Zauberkarten-Auren in Welteinheiten entlang der Spielfeld-Hochachse. 0 entspricht der Feldkarten-Position.")]
    public float spellAuraVerticalOffset = 20f;

    private static readonly int RampTexture = Shader.PropertyToID("_RampTexture");

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Mehr als ein ParticleController vorhanden. Alte Instanz wird behalten.");
            Destroy(this);
            return;
        }
        Instance = this;
    }

    public void PlayParticleEffect(Vector3 worldPosition, int particleIndex, Vector3 scale, Quaternion rotation, Transform parent = null)
        => SpawnParticle(worldPosition, particleIndex, scale, rotation, parent, null);

    public void PlayCentralFieldEffect(int particleIndex, Transform center, float scaleMultiplier = 1f,
        Texture2D colorRamp = null, float verticalOffset = 0f)
    {
        // The original field-card effect is centered at world zero.
        Vector3 position = (center ? center.up : Vector3.up) * verticalOffset;
        SpawnParticle(position, particleIndex, Vector3.one * (150f * scaleMultiplier),
            Quaternion.Euler(-90f, 0f, 0f), center, colorRamp);
    }

    private void SpawnParticle(Vector3 worldPosition, int particleIndex, Vector3 scale, Quaternion rotation,
        Transform parent, Texture2D colorRamp)
    {
        if (particleEffect == null || particleIndex < 0 || particleIndex >= particleEffect.Length || !particleEffect[particleIndex])
        {
            Debug.LogWarning($"Kein Partikeleffekt auf Index {particleIndex}.", this);
            return;
        }
        ParticleSystem prefab = particleEffect[particleIndex];
        ParticleSystem instance = Instantiate(prefab, worldPosition, rotation);

        if (parent != null)
        {
            // Parent setzen und Weltposition beibehalten
            instance.transform.SetParent(parent, true);
        }

        instance.transform.localScale = scale;

        if (colorRamp)
        {
            var properties = new MaterialPropertyBlock();
            foreach (var renderer in instance.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                renderer.GetPropertyBlock(properties);
                properties.SetTexture(RampTexture, colorRamp);
                renderer.SetPropertyBlock(properties);
            }
        }
        instance.Play();
        StartCoroutine(DestroyWhenFinished(instance));
    }

    private IEnumerator DestroyWhenFinished(ParticleSystem ps)
    {
        // Warte bis keine lebenden Partikel mehr da sind (inkl. Sub-Emitter)
        while (ps && ps.IsAlive(true)) yield return null;
        if (ps) Destroy(ps.gameObject);
    }
}

