using TCG;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The menu owns this graphic for one choice. Its canvas renders above both players' board cameras.
internal sealed class SpellSelectionPreview
{
    private static readonly Vector2 CardSize = new(180f, 250f);
    private const float Hover = 5f;
    private const float Gap = 16f;
    private readonly RectTransform viewport;
    private readonly RectTransform panel;
    private readonly Vector2 originalPosition;
    private readonly Vector3 originalScale;
    private readonly Image dimmer;
    private readonly Color originalTint;
    private RectTransform cardArea;
    private Vector2 lastViewportSize, lastPanelSize;
    private float started;

    internal SpellSelectionPreview(RectTransform viewport, RectTransform panel)
    {
        this.viewport = viewport;
        this.panel = panel;
        if (!panel) return;
        originalPosition = panel.anchoredPosition;
        originalScale = panel.localScale;
        dimmer = panel.parent.GetComponent<Image>();
        if (dimmer) originalTint = dimmer.color;
    }

    internal void Show(DeckCardDisplay template, DeckCard spell)
    {
        cardArea = new GameObject("Spell during selection", typeof(RectTransform), typeof(CanvasGroup))
            .GetComponent<RectTransform>();
        cardArea.SetParent(viewport, false);
        cardArea.gameObject.layer = viewport.gameObject.layer;
        cardArea.anchorMin = cardArea.anchorMax = cardArea.pivot = new Vector2(0.5f, 0.5f);
        cardArea.sizeDelta = CardSize;
        var group = cardArea.GetComponent<CanvasGroup>();
        group.alpha = 0.68f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var front = EffectCardPreview.Create(template, spell, cardArea, false);
        if (front)
        {
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(cardArea, front);
            float fit = Mathf.Min(CardSize.x / Mathf.Max(1f, bounds.size.x), CardSize.y / Mathf.Max(1f, bounds.size.y));
            front.localScale = Vector3.one * fit;
            front.anchoredPosition -= (Vector2)bounds.center * fit;
        }
        else if (spell.ArtworkSprite)
        {
            var artwork = cardArea.gameObject.AddComponent<Image>();
            artwork.sprite = spell.ArtworkSprite;
            artwork.preserveAspect = true;
            artwork.raycastTarget = false;
        }
        else
        {
            var name = cardArea.gameObject.AddComponent<TextMeshProUGUI>();
            name.text = string.IsNullOrWhiteSpace(spell.DisplayNameOverride) ? spell.name : spell.DisplayNameOverride;
            name.alignment = TextAlignmentOptions.Center;
            name.fontSize = 24f;
            name.raycastTarget = false;
        }
        if (dimmer)
        {
            Color tint = originalTint;
            tint.a = Mathf.Min(tint.a, 0.4f);
            dimmer.color = tint;
        }
        started = Time.unscaledTime;
        Update();
    }

    internal void Update()
    {
        if (!cardArea) return;
        Vector2 viewportSize = viewport.rect.size;
        Vector2 panelSize = panel ? panel.rect.size : Vector2.zero;
        if (viewportSize != lastViewportSize || panelSize != lastPanelSize)
        {
            lastViewportSize = viewportSize;
            lastPanelSize = panelSize;
            FitToScreen(viewportSize, panelSize);
        }
        cardArea.anchoredPosition = Vector2.up * (Hover * cardArea.localScale.y * Mathf.Sin((Time.unscaledTime - started) * 2.4f));
    }

    private void FitToScreen(Vector2 screen, Vector2 panelSize)
    {
        if (screen.x <= 0f || screen.y <= 0f) return;
        float cardScale = Mathf.Min(1f, Mathf.Min(screen.x * 0.4f / CardSize.x, screen.y * 0.48f / CardSize.y));
        cardArea.localScale = Vector3.one * cardScale;
        if (!panel || panelSize.x <= 0f || panelSize.y <= 0f) return;

        // Keep the spell exactly in the middle. Use the side or bottom shelf that fits the largest controls.
        Vector2 halfScreen = screen * 0.5f;
        float rightStart = CardSize.x * cardScale * 0.5f + Gap;
        float bottomStart = (CardSize.y * 0.5f + Hover) * cardScale + Gap;
        Vector2 panelExtent = Vector2.Scale(panelSize, new Vector2(originalScale.x, originalScale.y));
        float sideFit = Mathf.Min((halfScreen.x - rightStart - Gap) / panelExtent.x, (screen.y - 2f * Gap) / panelExtent.y);
        float bottomFit = Mathf.Min((screen.x - 2f * Gap) / panelExtent.x, (halfScreen.y - bottomStart - Gap) / panelExtent.y);
        bool right = sideFit >= bottomFit;
        panel.localScale = originalScale * Mathf.Clamp(right ? sideFit : bottomFit, 0.01f, 1f);
        panel.anchoredPosition = right
            ? Vector2.right * ((rightStart + halfScreen.x - Gap) * 0.5f)
            : Vector2.down * ((bottomStart + halfScreen.y - Gap) * 0.5f);
    }

    internal void Hide()
    {
        if (panel)
        {
            panel.anchoredPosition = originalPosition;
            panel.localScale = originalScale;
        }
        if (dimmer) dimmer.color = originalTint;
        if (!cardArea) return;
        cardArea.gameObject.SetActive(false);
        Object.Destroy(cardArea.gameObject);
        cardArea = null;
    }
}
