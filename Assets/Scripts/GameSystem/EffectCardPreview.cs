using TMPro;
using TCG;
using UnityEngine;
using UnityEngine.UI;

// Copies only the existing card's graphics. No card, caster, button, hover or lifecycle script is cloned.
internal static class EffectCardPreview
{
    public static RectTransform Create(DeckCardDisplay template, DeckCard card, Transform parent, bool thumbnail)
    {
        if (!template || !card || !template.artworkImage) return null;

        Transform visual = template.artworkImage.transform;
        while (visual.parent && visual.parent != template.transform)
            visual = visual.parent;
        if (visual == template.transform || visual.parent != template.transform || !(visual is RectTransform visualRect)) return null;

        var root = CopyGraphics(visualRect, parent, template, card, thumbnail);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
        root.anchoredPosition3D = Vector3.zero;
        root.localRotation = Quaternion.identity;
        root.localScale = Vector3.one;
        return root;
    }

    private static RectTransform CopyGraphics(RectTransform source, Transform parent,
        DeckCardDisplay template, DeckCard card, bool thumbnail)
    {
        var copy = new GameObject(source.name, typeof(RectTransform)).GetComponent<RectTransform>();
        copy.SetParent(parent, false);
        copy.gameObject.layer = parent.gameObject.layer;
        copy.anchorMin = source.anchorMin;
        copy.anchorMax = source.anchorMax;
        copy.pivot = source.pivot;
        copy.sizeDelta = source.sizeDelta;
        copy.anchoredPosition3D = source.anchoredPosition3D;
        copy.localScale = source.localScale;
        copy.localRotation = source.localRotation;

        var image = source.GetComponent<Image>();
        if (image)
        {
            var graphic = copy.gameObject.AddComponent<Image>();
            graphic.sprite = image == template.artworkImage ? card.ArtworkSprite : image.sprite;
            graphic.material = image.material;
            graphic.color = image.color;
            graphic.type = image.type;
            graphic.preserveAspect = image.preserveAspect;
            graphic.fillCenter = image.fillCenter;
            graphic.fillMethod = image.fillMethod;
            graphic.fillAmount = image.fillAmount;
            graphic.fillClockwise = image.fillClockwise;
            graphic.fillOrigin = image.fillOrigin;
            graphic.pixelsPerUnitMultiplier = image.pixelsPerUnitMultiplier;
            graphic.raycastTarget = false;
            graphic.enabled = image.enabled;
        }

        var text = source.GetComponent<TextMeshProUGUI>();
        if (text)
        {
            var label = copy.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = text.font;
            label.fontSharedMaterial = text.fontSharedMaterial;
            label.fontSize = text.fontSize;
            label.fontStyle = text.fontStyle;
            label.color = text.color;
            label.alignment = text.alignment;
            label.enableAutoSizing = text.enableAutoSizing;
            label.fontSizeMin = text.fontSizeMin;
            label.fontSizeMax = text.fontSizeMax;
            label.textWrappingMode = text.textWrappingMode;
            label.overflowMode = text.overflowMode;
            label.margin = text.margin;
            label.characterSpacing = text.characterSpacing;
            label.lineSpacing = text.lineSpacing;
            label.richText = text.richText;
            label.text = CardText(text, template, card);
            label.raycastTarget = false;
            label.enabled = text.enabled;
        }

        if (source.GetComponent<RectMask2D>()) copy.gameObject.AddComponent<RectMask2D>();
        var mask = source.GetComponent<Mask>();
        if (mask)
        {
            var previewMask = copy.gameObject.AddComponent<Mask>();
            previewMask.showMaskGraphic = mask.showMaskGraphic;
            if (!thumbnail && source == template.artworkImage.transform.parent && image && image.color.a <= 0.01f)
            {
                // The card uses a nearly transparent sprite as its artwork stencil. Fading that
                // tint can discard the stencil itself. Write its shape without drawing its color.
                var maskImage = copy.GetComponent<Image>();
                Color tint = maskImage.color;
                tint.a = 1f;
                maskImage.color = tint;
                previewMask.showMaskGraphic = false;
            }
        }

        foreach (Transform child in source)
        {
            // These controls never belong in an activation preview, even when enabled on the template.
            if (!(child is RectTransform rect) || child.name == "Remove" || child.name == "BackFrame") continue;
            bool visible = child.gameObject.activeSelf;
            if (child.gameObject == template.figureInfoRoot) visible = card.IsFigure;
            if (child.gameObject == template.spellInfoRoot) visible = card.IsSpell;
            if (!visible || child.name == "Button") continue;
            if (thumbnail && child.GetComponent<TextMeshProUGUI>()) continue;
            CopyGraphics(rect, copy, template, card, thumbnail);
        }
        return copy;
    }

    private static string CardText(TextMeshProUGUI text, DeckCardDisplay template, DeckCard card)
    {
        if (text == template.nameText)
            return string.IsNullOrEmpty(card.DisplayNameOverride) ? card.name : card.DisplayNameOverride;
        if (text == template.typeText) return card.CardType.ToString();
        if (text == template.costText || text == template.costText_upside) return card.PlayerLoadCost.ToString();
        if (text == template.descriptionText) return card.Description;
        if (text == template.variantText) return card.CardVariant;
        if (card.Figure_SO_Data)
        {
            if (text == template.atkText) return card.Figure_SO_Data.FIGURE_ATK.ToString();
            if (text == template.defText) return card.Figure_SO_Data.FIGURE_DEF.ToString();
        }
        if (text == template.spellTitleText && card.SpecialMoveData) return card.SpecialMoveData.name;
        return text.text;
    }
}
