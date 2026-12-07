using System.Collections.Generic;
using UnityEngine;

// Hover and impact contribute to one property block per material slot. An impact never captures hover as its baseline.
[DisallowMultipleComponent]
public sealed class FigureSurfaceTint : MonoBehaviour
{
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");

    private sealed class Surface
    {
        public Renderer Renderer;
        public Material Material;
        public int Slot, Property;
        public readonly MaterialPropertyBlock Original = new();
        public readonly MaterialPropertyBlock Working = new();
        public Color BaseColor;
    }

    private readonly List<Surface> surfaces = new();
    private float hover, hoverTarget, hoverDuration, impact;
    private Color hoverColor, impactColor;
    private bool blocksApplied;

    internal static FigureSurfaceTint For(Transform model)
    {
        return model.TryGetComponent<FigureSurfaceTint>(out var tint)
            ? tint : model.gameObject.AddComponent<FigureSurfaceTint>();
    }

    private void Awake()
    {
        var materials = new List<Material>();
        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer)) continue;
            renderer.GetSharedMaterials(materials);
            for (int i = 0; i < materials.Count; i++)
            {
                var material = materials[i];
                if (!material) continue;
                int property = material.HasProperty(BaseColor) ? BaseColor : ColorProperty;
                if (material.HasProperty(property))
                    surfaces.Add(new Surface { Renderer = renderer, Material = material, Slot = i, Property = property });
            }
        }
        enabled = false;
    }

    internal void SetHover(float target, Color color, float duration)
    {
        hoverTarget = target;
        hoverColor = color;
        hoverDuration = duration;
        if (duration <= 0f) hover = target;
        UpdateTint();
    }

    internal void SetImpact(Color color, float strength)
    {
        impactColor = color;
        impact = strength;
        UpdateTint();
    }

    private void LateUpdate()
    {
        hover = Mathf.MoveTowards(hover, hoverTarget, Time.unscaledDeltaTime / Mathf.Max(0.001f, hoverDuration));
        UpdateTint();
    }

    private void UpdateTint()
    {
        bool fading = hover != hoverTarget;
        if (hover == 0f && impact == 0f)
        {
            RestoreBlocks();
            enabled = fading;
            return;
        }

        if (!blocksApplied) CaptureBlocks();
        foreach (var surface in surfaces)
        {
            if (!surface.Renderer) continue;
            Color baseline = surface.BaseColor;
            Color light = hover >= 0f ? Color.white + hoverColor * hover : Color.white * (1f + hover);
            Color hoverTint = baseline * light;
            Color combined = Color.Lerp(hoverTint, impactColor, impact);
            combined.a = impact > 0f ? Mathf.Lerp(baseline.a, impactColor.a, impact) : baseline.a;
            surface.Working.SetColor(surface.Property, combined);
            surface.Renderer.SetPropertyBlock(surface.Working, surface.Slot);
        }

        enabled = fading;
    }

    private void CaptureBlocks()
    {
        foreach (var surface in surfaces)
        {
            if (!surface.Renderer || !surface.Material) continue;
            surface.Renderer.GetPropertyBlock(surface.Original, surface.Slot);
            surface.Renderer.GetPropertyBlock(surface.Working, surface.Slot);
            if (surface.Working.isEmpty) surface.Renderer.GetPropertyBlock(surface.Working);
            surface.BaseColor = surface.Working.HasColor(surface.Property) ? surface.Working.GetColor(surface.Property)
                : surface.Material.GetColor(surface.Property);
        }
        blocksApplied = true;
    }

    private void RestoreBlocks()
    {
        if (!blocksApplied) return;
        foreach (var surface in surfaces)
            if (surface.Renderer)
                surface.Renderer.SetPropertyBlock(surface.Original.isEmpty ? null : surface.Original, surface.Slot);
        blocksApplied = false;
    }

    private void OnDestroy() => RestoreBlocks();
}
