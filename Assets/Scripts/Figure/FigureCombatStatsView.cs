using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class FigureCombatStatsView : MonoBehaviour
{
    [Header("Arrangement above HP (at 900 px screen height)")]
    [SerializeField, Tooltip("Horizontal and vertical adjustment from the shared vitals panel.")]
    private Vector2 offset;
    [SerializeField, Min(0.5f), Tooltip("Scales the combat row around its bottom edge, including its icons and text.")]
    private float rowScale = 1f;
    [SerializeField, Min(12f), Tooltip("Height of the combat row before scaling.")]
    private float rowHeight = 22f;
    [SerializeField, Min(0f), Tooltip("Space between this row and HP. Mana keeps its spacing from HP.")]
    private float gapAboveHealth = 3f;
    [SerializeField, Min(0.5f), Tooltip("Width relative to the HP and mana bars.")]
    private float relativeWidth = 1.06f;
    [SerializeField, Tooltip("Relative widths of the suit, attack and defense columns (X, Y and Z).")]
    private Vector3 columnWeights = new Vector3(0.7f, 1f, 1f);
    [SerializeField, Tooltip("Horizontal adjustment of each column's content. The dividers stay in place.")]
    private Vector3 columnOffsets;
    [SerializeField, Min(0f), Tooltip("Horizontal padding inside each combat column.")]
    private float cellPadding = 2.5f;
    [SerializeField, Min(0f), Tooltip("Space between icons, numbers and the change indicators.")]
    private float itemSpacing = 1.4f;
    [SerializeField, Min(5f), Tooltip("Preferred size of combat numbers. Long values shrink to fit their cell.")]
    private float numberSize = 13f;
    [SerializeField, Min(4f), Tooltip("Maximum side length of the figure suit.")]
    private float signSize = 16f;
    [SerializeField, Min(4f), Tooltip("Maximum side length of the sword and shield icons.")]
    private float iconSize = 11.5f;
    [SerializeField, Tooltip("Width and height of the arrows. Set either to zero to hide them.")]
    private Vector2 indicatorSize = new Vector2(4.5f, 3f);
    [SerializeField, Min(0f), Tooltip("Thickness of the outline and inner dividers, before scaling.")]
    private float borderWidth = 1f;
    [SerializeField, Min(0f), Tooltip("Corner radius of the combat row, before scaling.")]
    private float cornerRadius = 3.5f;
    [SerializeField, Range(0f, 1f), Tooltip("Opacity of the separators between columns.")]
    private float dividerStrength = 0.72f;

    [Header("Visible elements and sprites")]
    [SerializeField, Tooltip("Show the suit of the current figure.")]
    private bool showSign = true;
    [SerializeField, Tooltip("Show the current attack and its difference from the base stat.")]
    private bool showAttack = true;
    [SerializeField, Tooltip("Show the current defense and its difference from the base stat.")]
    private bool showDefense = true;
    [SerializeField, Tooltip("Sprites used for the respective figure suits.")]
    private Sprite heart, spade, club, diamond;
    [SerializeField, Tooltip("Sprite used beside the current attack number.")]
    private Sprite sword;
    [SerializeField, Tooltip("Sprite used beside the current defense number.")]
    private Sprite shield;

    [Header("Palette and feedback")]
    [SerializeField, Tooltip("Dark fill behind the combat row.")]
    private Color panelColor = new Color(0.045f, 0.057f, 0.054f, 0.98f);
    [SerializeField, Tooltip("Warm outline and divider color.")]
    private Color rimColor = new Color(0.55f, 0.44f, 0.28f);
    [SerializeField, Tooltip("Tint of the suit. White retains the brightness of the source sprite.")]
    private Color signColor = Color.white;
    [SerializeField, Tooltip("Tint of the sword and shield.")]
    private Color iconColor = new Color(0.89f, 0.81f, 0.64f);
    [SerializeField, Tooltip("Text color at the base stat.")]
    private Color neutralColor = new Color(1f, 0.95f, 0.84f);
    [SerializeField, Tooltip("Text and up arrow above the base stat.")]
    private Color buffColor = new Color(0.53f, 0.87f, 0.67f);
    [SerializeField, Tooltip("Text and down arrow below the base stat.")]
    private Color debuffColor = new Color(1f, 0.56f, 0.49f);
    [SerializeField, Min(0f), Tooltip("Seconds for a changed number to settle. Set to zero to disable the pulse.")]
    private float pulseDuration = 0.22f;
    [SerializeField, Range(0f, 0.3f), Tooltip("Maximum fractional growth of the number immediately after a stat change.")]
    private float pulseScale = 0.13f;
    [SerializeField, Min(0f), Tooltip("Seconds for the rim to fade in or out when the pointer crosses the figure.")]
    private float hoverDuration = 0.16f;
    [SerializeField, Range(0f, 1f), Tooltip("How far the combat rim lightens toward the icon color on hover.")]
    private float hoverStrength = 0.58f;

    private FigureVitalsGraphic graphic;
    private Display_Figure figure;
    private Image sign;
    private Stat attack, defense;
    private string shownSign;
    private float hoverBlend;
    private bool hovered, wasVisible, layoutDirty = true;

    private struct Stat
    {
        public TextMeshProUGUI Label;
        public Image Icon;
        public Vector2 Arrow;
        public int Value, Direction;
        public Color Tint;
        public float Pulse;
    }

    internal void Initialize(FigureVitalsGraphic panel, Display_Figure source)
    {
        graphic = panel;
        figure = source;
        sign = CreateIcon("Suit", null);
        attack = CreateStat("Attack", source.atkText, sword);
        defense = CreateStat("Defense", source.defText, shield);
    }

    private Stat CreateStat(string name, TMP_Text source, Sprite sprite)
    {
        var label = FigureVitalsView.CreateLabel(name, source, graphic.transform);
        label.fontStyle = FontStyles.Bold;
        label.enableAutoSizing = true;
        label.fontSizeMin = 5f;
        return new Stat { Label = label, Icon = CreateIcon(name + " icon", sprite) };
    }

    private Image CreateIcon(string name, Sprite sprite)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.layer = graphic.gameObject.layer;
        obj.transform.SetParent(graphic.transform, false);
        var image = obj.GetComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;
        image.sprite = sprite;
        return image;
    }

    private void OnValidate() => layoutDirty = true;

    internal void SetHovered(bool value) => hovered = value;

    internal void Refresh(float barWidth, float healthTop, bool vitalsLayoutChanged)
    {
        bool visible = isActiveAndEnabled && (showSign || showAttack || showDefense);
        if (!visible)
        {
            if (wasVisible) Hide();
            return;
        }

        bool reset = !wasVisible;
        bool layout = layoutDirty || vitalsLayoutChanged || reset || shownSign != figure.FIGURE_TYPE;
        if (layout)
        {
            shownSign = figure.FIGURE_TYPE;
            sign.sprite = shownSign?.Trim() switch
            {
                "Heart" => heart,
                "Spade" => spade,
                "Club" => club,
                "Diamond" => diamond,
                _ => null
            };
            sign.gameObject.SetActive(showSign && sign.sprite);
            Layout(barWidth, healthTop, sign.gameObject.activeSelf);
            layoutDirty = false;
        }

        float delta = Time.unscaledDeltaTime;
        UpdateStat(ref attack, figure.FIGURE_ATK, figure.ORIGINAL_ATK, reset, layout, delta);
        UpdateStat(ref defense, figure.FIGURE_DEF, figure.ORIGINAL_DEF, reset, layout, delta);
        float hoverTarget = hovered ? 1f : 0f;
        hoverBlend = hoverDuration > 0f ? Mathf.MoveTowards(hoverBlend, hoverTarget, delta / hoverDuration) : hoverTarget;
        Color border = Color.Lerp(rimColor, iconColor, Mathf.SmoothStep(0f, 1f, hoverBlend) * hoverStrength);
        graphic.SetCombatState(border, showAttack ? attack.Direction : 0, attack.Tint, showDefense ? defense.Direction : 0, defense.Tint);
        wasVisible = true;
    }

    internal void Hide()
    {
        if (!graphic || !wasVisible) return;
        wasVisible = false;
        hovered = false;
        hoverBlend = 0f;
        sign.gameObject.SetActive(false);
        SetVisible(attack, false);
        SetVisible(defense, false);
        graphic.ConfigureCombatPanel(default, default, default, default, default, default, panelColor);
    }

    private void Layout(float barWidth, float healthTop, bool signVisible)
    {
        SetVisible(attack, showAttack);
        SetVisible(defense, showDefense);
        if (!signVisible && !showAttack && !showDefense)
        {
            graphic.ConfigureCombatPanel(default, default, default, default, default, default, panelColor);
            return;
        }

        float signWeight = Mathf.Max(0.25f, columnWeights.x);
        float attackWeight = Mathf.Max(0.25f, columnWeights.y);
        float defenseWeight = Mathf.Max(0.25f, columnWeights.z);
        float unit = Mathf.Max(26f, barWidth * relativeWidth / (signWeight + attackWeight + defenseWeight)) * rowScale;
        float suitWidth = signVisible ? unit * signWeight : 0f;
        float attackWidth = showAttack ? unit * attackWeight : 0f;
        float defenseWidth = showDefense ? unit * defenseWeight : 0f;
        float width = suitWidth + attackWidth + defenseWidth;
        float smallestStatWidth = showAttack && showDefense ? Mathf.Min(attackWidth, defenseWidth) : Mathf.Max(attackWidth, defenseWidth);
        float arrowHeight = Mathf.Clamp(indicatorSize.y * rowScale, 0f, rowHeight * rowScale * 0.6f);
        float arrowWidth = arrowHeight > 0f ? Mathf.Clamp(indicatorSize.x * rowScale, 0f, smallestStatWidth * 0.2f) : 0f;
        float height = rowHeight * rowScale;
        var panel = new Rect(offset.x - width * 0.5f, healthTop + gapAboveHealth + offset.y, width, height);
        float x = panel.xMin;
        float y = panel.center.y;
        float signDivider = panel.xMin, statDivider = panel.xMin;
        if (signVisible)
        {
            float size = Mathf.Min(signSize * rowScale, suitWidth - 2f * rowScale, height - 2f * rowScale);
            float shift = Mathf.Clamp(columnOffsets.x * rowScale, -(suitWidth - size) * 0.5f, (suitWidth - size) * 0.5f);
            PlaceIcon(sign, new Vector2(x + suitWidth * 0.5f + shift, y), size, signColor);
            x += suitWidth;
            if (showAttack || showDefense) signDivider = x;
        }
        if (showAttack)
        {
            LayoutStat(ref attack, x, y, attackWidth, height, sword, columnOffsets.y, arrowWidth);
            x += attackWidth;
            if (showDefense) statDivider = x;
        }
        if (showDefense) LayoutStat(ref defense, x, y, defenseWidth, height, shield, columnOffsets.z, arrowWidth);

        graphic.ConfigureCombatPanel(panel, new Vector2(signDivider, statDivider), attack.Arrow, defense.Arrow,
            new Vector2(arrowWidth, arrowHeight),
            new Vector3(borderWidth * rowScale, cornerRadius * rowScale, dividerStrength), panelColor);
    }

    private void LayoutStat(ref Stat stat, float x, float y, float width, float height, Sprite sprite, float offsetX, float indicatorWidth)
    {
        float padding = Mathf.Min(cellPadding * rowScale, width * 0.18f, height * 0.25f);
        float shift = Mathf.Clamp(offsetX * rowScale, -padding * 0.8f, padding * 0.8f);
        float spacing = Mathf.Min(itemSpacing * rowScale, width * 0.08f);
        float size = sprite ? Mathf.Min(iconSize * rowScale, width * 0.37f, height - 2f * padding) : 0f;
        stat.Icon.sprite = sprite;
        stat.Icon.gameObject.SetActive(sprite);
        PlaceIcon(stat.Icon, new Vector2(x + padding + size * 0.5f + shift, y), size, iconColor);
        float left = x + padding + size + (sprite ? spacing : 0f) + shift;
        float right = x + width - padding - indicatorWidth - (indicatorWidth > 0f ? spacing : 0f) + shift;
        stat.Label.rectTransform.anchoredPosition = new Vector2((left + right) * 0.5f, y + 0.5f * rowScale);
        stat.Label.rectTransform.sizeDelta = new Vector2(Mathf.Max(1f, right - left), height - 2f * padding);
        stat.Label.fontSizeMax = numberSize * rowScale;
        stat.Label.fontSizeMin = Mathf.Min(5f * rowScale, stat.Label.fontSizeMax);
        stat.Arrow = new Vector2(x + width - padding - indicatorWidth * 0.5f + shift, y);
    }

    private static void PlaceIcon(Image image, Vector2 center, float size, Color tint)
    {
        image.color = tint;
        image.rectTransform.anchoredPosition = center;
        image.rectTransform.sizeDelta = Vector2.one * Mathf.Max(0f, size);
    }

    private static void SetVisible(Stat stat, bool visible)
    {
        stat.Label.gameObject.SetActive(visible);
        stat.Icon.gameObject.SetActive(visible && stat.Icon.sprite);
    }

    private void UpdateStat(ref Stat stat, int value, int baseline, bool reset, bool layout, float delta)
    {
        int direction = value.CompareTo(baseline);
        bool changed = value != stat.Value || direction != stat.Direction;
        if (reset || value != stat.Value)
            stat.Label.text = value.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (changed || layout)
        {
            stat.Value = value;
            stat.Direction = direction;
            stat.Tint = direction > 0 ? buffColor : direction < 0 ? debuffColor : neutralColor;
            stat.Label.color = stat.Tint;
        }

        float previousPulse = stat.Pulse;
        if (reset || pulseDuration <= 0f) stat.Pulse = 0f;
        else if (changed) stat.Pulse = 1f;
        else if (previousPulse > 0f) stat.Pulse = Mathf.Max(0f, previousPulse - delta / pulseDuration);

        if (reset || previousPulse != stat.Pulse || (layout && stat.Pulse > 0f))
            stat.Label.rectTransform.localScale = Vector3.one * (1f + pulseScale * stat.Pulse * stat.Pulse);
    }
}
