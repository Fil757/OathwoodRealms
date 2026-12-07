using TMPro;
using UnityEngine;

[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
public sealed class FigureVitalsView : MonoBehaviour
{
    [Header("Figur und vorhandene Balken")]
    [Tooltip("Liefert die aktuellen Lebenspunkte und das Figuren-Mana.")]
    [SerializeField] private Display_Figure figure;
    [Tooltip("Vorhandener HP-Balken. Seine Datenbindung bleibt für die bisherigen Effektaufrufe erhalten.")]
    [SerializeField] private RectTransform legacyHealth;
    [Tooltip("Vorhandener Mana-Balken. Seine Datenbindung bleibt für die bisherigen Effektaufrufe erhalten.")]
    [SerializeField] private RectTransform legacyMana;

    [Header("Ausrichtung und Position")]
    [Tooltip("Richtet die Anzeige parallel zur Brettkamera aus und hält beide Spieleransichten aufrecht.")]
    [SerializeField] private bool faceCamera = true;
    [Tooltip("Zusätzliche Euler-Drehung relativ zur Kamera oder zum Figurenanker.")]
    [SerializeField] private Vector3 rotationOffset;
    [Tooltip("Ankerversatz in lokalen Einheiten der Model-Gruppe, relativ zu Health_Load.")]
    [SerializeField] private Vector3 anchorOffset = new Vector3(14.7f, 109.5f, 31.2f);
    [Tooltip("Versatz auf dem Bildschirm bei 900 Pixeln Bildhöhe. Negative Y-Werte verschieben nach unten.")]
    [SerializeField] private Vector2 screenOffset = new Vector2(0f, -128f);
    [Min(0f), Tooltip("Zieht die Anzeige zur Kamera, um Überdeckungen am Figurenfuß zu reduzieren. Die Bildschirmposition bleibt dabei gleich.")]
    [SerializeField] private float depthBias = 150f;

    [Header("Abmessungen bei 900 Pixeln Bildhöhe")]
    [Min(20f), Tooltip("Breite beider Balken.")]
    [SerializeField] private float width = 87f;
    [Min(6f), Tooltip("Höhe eines Balkens.")]
    [SerializeField] private float height = 15f;
    [Min(0f), Tooltip("Vertikaler Abstand zwischen HP und Mana.")]
    [SerializeField] private float gap = 2f;
    [Min(0.1f), Tooltip("Gemeinsamer Größenfaktor für Balken und Zahlen.")]
    [SerializeField] private float scale = 1f;
    [Min(0f), Tooltip("Rundung der Balkenenden.")]
    [SerializeField] private float cornerRadius = 4f;
    [Min(0f), Tooltip("Stärke der warmen Kontur um die dunkle Vertiefung.")]
    [SerializeField] private float rimThickness = 1f;

    [Header("Farben und Verlauf")]
    [Tooltip("Farbe des leeren Balkens.")]
    [SerializeField] private Color track = new Color(0.072f, 0.062f, 0.054f, 0.97f);
    [Tooltip("Konturfarbe.")]
    [SerializeField] private Color rim = new Color(0.58f, 0.4f, 0.23f, 1f);
    [Tooltip("Helle Oberkante der HP-Füllung.")]
    [SerializeField] private Color healthLight = new Color(0.24f, 0.48f, 0.27f);
    [Tooltip("Dunkle Unterkante der HP-Füllung.")]
    [SerializeField] private Color healthDark = new Color(0.08f, 0.24f, 0.13f);
    [Tooltip("Helle Oberkante der Mana-Füllung.")]
    [SerializeField] private Color manaLight = new Color(0.20f, 0.43f, 0.60f);
    [Tooltip("Dunkle Unterkante der Mana-Füllung.")]
    [SerializeField] private Color manaDark = new Color(0.06f, 0.17f, 0.31f);
    [Tooltip("Färbt die HP-Füllung bei höchstens 35 Prozent verbleibenden Lebenspunkten um.")]
    [SerializeField] private Color criticalHealth = new Color(0.55f, 0.19f, 0.13f);
    [Tooltip("Farbe der Zahlen.")]
    [SerializeField] private Color textColor = new Color(1f, 0.96f, 0.86f);
    [Range(0f, 1f), Tooltip("Deckkraft der gesamten Anzeige.")]
    [SerializeField] private float opacity = 1f;

    [Header("Übergänge und Verbrauchsfeedback")]
    [Min(0f), Tooltip("Sekunden zwischen zwei Füllständen. Bei 0 springt die Darstellung direkt zum neuen Wert.")]
    [SerializeField] private float fillDuration = 0.20f;
    [Min(0f), Tooltip("Abklingdauer des kurzen Aufhellens bei Schaden oder Manaverbrauch.")]
    [SerializeField] private float feedbackDuration = 0.25f;
    [Range(0f, 1f), Tooltip("Stärke des Aufhellens bei Schaden oder Manaverbrauch.")]
    [SerializeField] private float feedbackStrength = 0.36f;

    private const float ReferenceHeight = 900f;
    private Canvas canvas;
    private Camera fallbackCamera;
    private FigureVitalsGraphic graphic;
    private FigureCombatStatsView combatStats;
    private TextMeshProUGUI healthLabel, manaLabel;
    private CanvasGroup visibility, oldHealth, oldMana;
    private float oldHealthAlpha, oldManaAlpha;
    private bool layoutDirty = true;
    private bool poseDirty = true;
    private Vector3 lastAnchor, lastScale;
    private Quaternion lastRotation, lastAnchorRotation;
    private Matrix4x4 lastProjection, lastCameraMatrix;
    private int shownHealth, shownMaxHealth, shownMana;
    private bool hasValues;
    private Gauge health, mana;

    private struct Gauge
    {
        private float start, target, elapsed, pulse;
        public float Fill { get; private set; }
        public float Pulse => pulse;

        public void Set(float value, bool reset)
        {
            if (reset)
            {
                start = target = Fill = value;
                elapsed = pulse = 0f;
            }
            else if (target != value)
            {
                if (value < target) pulse = 1f;
                start = Fill;
                target = value;
                elapsed = 0f;
            }
        }

        public void Advance(float delta, float duration, float pulseDuration)
        {
            if (Fill != target)
            {
                float t = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
                Fill = Mathf.SmoothStep(start, target, t);
                elapsed += delta;
            }
            if (pulse > 0f)
                pulse = pulseDuration > 0f ? Mathf.Max(0f, pulse - delta / pulseDuration) : 0f;
        }
    }

    private void Awake()
    {
        if (!figure || !legacyHealth || !legacyMana)
        {
            enabled = false;
            return;
        }

        canvas = GetComponentInParent<Canvas>();
        oldHealth = GetVisibility(legacyHealth);
        oldMana = GetVisibility(legacyMana);
        oldHealthAlpha = oldHealth.alpha;
        oldManaAlpha = oldMana.alpha;

        var view = new GameObject("Figure Vitals", typeof(RectTransform), typeof(CanvasGroup), typeof(FigureVitalsGraphic));
        view.layer = gameObject.layer;
        view.transform.SetParent(transform, false);
        visibility = view.GetComponent<CanvasGroup>();
        visibility.blocksRaycasts = false;
        visibility.interactable = false;
        graphic = view.GetComponent<FigureVitalsGraphic>();
        graphic.raycastTarget = false;
        healthLabel = CreateLabel("HP", figure.healthText, view.transform);
        manaLabel = CreateLabel("Mana", figure.loadText, view.transform);
        if (TryGetComponent(out combatStats)) combatStats.Initialize(graphic, figure);
    }

    private static CanvasGroup GetVisibility(RectTransform root)
    {
        return root.TryGetComponent<CanvasGroup>(out var group) ? group : root.gameObject.AddComponent<CanvasGroup>();
    }

    internal static TextMeshProUGUI CreateLabel(string label, TMP_Text source, Transform parent)
    {
        var obj = new GameObject(label, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.layer = parent.gameObject.layer;
        obj.transform.SetParent(parent, false);
        var text = obj.GetComponent<TextMeshProUGUI>();
        if (source && source.font)
            text.font = source.font;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    private void OnEnable()
    {
        if (!graphic) return;
        oldHealth.alpha = oldMana.alpha = 0f;
        graphic.gameObject.SetActive(true);
        hasValues = false;
        layoutDirty = true;
        Refresh();
    }

    private void OnDisable()
    {
        if (oldHealth) oldHealth.alpha = oldHealthAlpha;
        if (oldMana) oldMana.alpha = oldManaAlpha;
        if (combatStats) combatStats.Hide();
        if (graphic) graphic.gameObject.SetActive(false);
    }

    private void OnTransformParentChanged()
    {
        canvas = GetComponentInParent<Canvas>();
        poseDirty = true;
    }

    private void OnValidate() => layoutDirty = true;
    private void LateUpdate() => Refresh();

    private void Refresh()
    {
        if (!figure || !graphic) return;
        bool layoutChanged = layoutDirty;
        if (layoutChanged)
        {
            layoutDirty = false;
            poseDirty = true;
            graphic.Configure(width, height, gap, cornerRadius, rimThickness, track, rim);
            float center = (height + gap) * 0.5f;
            LayoutLabel(healthLabel, center);
            LayoutLabel(manaLabel, -center);
        }

        int hp = figure.FIGURE_HEALTH;
        int maxHp = figure.FIGURE_MAX_HEALTH;
        int load = figure.FIGURE_LOAD;
        if (!hasValues || hp != shownHealth || maxHp != shownMaxHealth)
        {
            healthLabel.SetText("{0} / {1}", Mathf.Max(0, hp), Mathf.Max(0, maxHp));
            health.Set(maxHp > 0 ? Mathf.Clamp01(hp / (float)maxHp) : 0f, !hasValues);
            shownHealth = hp;
            shownMaxHealth = maxHp;
        }
        if (!hasValues || load != shownMana)
        {
            int manaValue = Mathf.Clamp(load, 0, Display_Figure.MaxLoad);
            manaLabel.SetText("{0} / {1}", manaValue, Display_Figure.MaxLoad);
            mana.Set(manaValue / (float)Display_Figure.MaxLoad, !hasValues);
            shownMana = load;
        }
        hasValues = true;

        float delta = Time.unscaledDeltaTime;
        health.Advance(delta, fillDuration, feedbackDuration);
        mana.Advance(delta, fillDuration, feedbackDuration);
        bool critical = maxHp > 0 && hp / (float)maxHp <= 0.35f;
        graphic.SetFills(health.Fill, mana.Fill,
            Color.Lerp(critical ? criticalHealth : healthLight, textColor, health.Pulse * feedbackStrength),
            critical ? Color.Lerp(criticalHealth, Color.black, 0.55f) : healthDark,
            Color.Lerp(manaLight, textColor, mana.Pulse * feedbackStrength), manaDark);
        if (combatStats) combatStats.Refresh(width, height + gap * 0.5f, layoutChanged);
        UpdatePose();
    }

    private void LayoutLabel(TextMeshProUGUI label, float y)
    {
        label.color = textColor;
        label.fontSize = height * 0.78f;
        label.rectTransform.sizeDelta = new Vector2(width - 4f, height);
        label.rectTransform.anchoredPosition = new Vector2(0f, y + 0.5f);
    }

    private void UpdatePose()
    {
        Camera camera = canvas ? canvas.rootCanvas.worldCamera : null;
        if (!camera)
        {
            if (!fallbackCamera || !fallbackCamera.isActiveAndEnabled) fallbackCamera = Camera.main;
            camera = fallbackCamera;
        }
        if (!camera)
        {
            poseDirty = true;
            if (visibility.alpha != 0f) visibility.alpha = 0f;
            return;
        }

        Vector3 anchor = transform.position + transform.parent.TransformVector(anchorOffset);
        Vector3 parentScale = transform.lossyScale;
        Quaternion anchorRotation = transform.rotation;
        Quaternion rotation = (faceCamera ? camera.transform.rotation : anchorRotation) * Quaternion.Euler(rotationOffset);
        Matrix4x4 projection = camera.projectionMatrix;
        Matrix4x4 cameraMatrix = camera.worldToCameraMatrix;
        if (!poseDirty && anchor == lastAnchor && parentScale == lastScale && rotation == lastRotation &&
            anchorRotation == lastAnchorRotation &&
            projection == lastProjection && cameraMatrix == lastCameraMatrix)
            return;
        poseDirty = false;
        lastAnchor = anchor;
        lastScale = parentScale;
        lastRotation = rotation;
        lastAnchorRotation = anchorRotation;
        lastProjection = projection;
        lastCameraMatrix = cameraMatrix;

        Vector3 point = camera.WorldToViewportPoint(anchor);
        bool visible = point.z > camera.nearClipPlane && point.z < camera.farClipPlane;
        visibility.alpha = visible ? opacity : 0f;
        if (!visible) return;
        point.x += screenOffset.x / (ReferenceHeight * camera.aspect);
        point.y += screenOffset.y / ReferenceHeight;
        point.z = Mathf.Max(camera.nearClipPlane + 0.01f, point.z - depthBias);
        Vector3 world = camera.ViewportToWorldPoint(point);
        float unit = Vector3.Distance(world, camera.ViewportToWorldPoint(point + Vector3.up)) / ReferenceHeight * scale;
        RectTransform panel = graphic.rectTransform;
        panel.SetPositionAndRotation(world, rotation);

        // Measure the inherited basis in the chosen orientation. Figure layouts can scale the anchor.
        Quaternion local = panel.localRotation;
        panel.localScale = new Vector3(
            unit / Mathf.Max(0.0001f, transform.TransformVector(local * Vector3.right).magnitude),
            unit / Mathf.Max(0.0001f, transform.TransformVector(local * Vector3.up).magnitude),
            unit / Mathf.Max(0.0001f, transform.TransformVector(local * Vector3.forward).magnitude));
    }
}
