using System.Collections.Generic;
using TMPro;
using TCG;
using UnityEngine;
using UnityEngine.UI;

// Scene-local presentation. Never invokes a move, waits on a runner, or changes gameplay state.
[DisallowMultipleComponent]
public class EffectFeedbackUI : MonoBehaviour
{
    public enum EffectKind { Artifact, Figure, Trap }

    [System.Serializable]
    public sealed class OverlaySettings
    {
        [Min(0f), Tooltip("Zeit bis zur vollen Deckkraft in Sekunden.")]
        public float fadeInSeconds = 0.28f;
        [Range(0.05f, 10f), Tooltip("Größe beim Start. 1 entspricht 100 %, 10 entspricht 1000 % der Vorschaugröße.")]
        public float startScale = 0.32f;
        [Range(0.05f, 10f), Tooltip("Größe am Ende des Ausblendens. 1 entspricht 100 %, 10 entspricht 1000 % der Vorschaugröße.")]
        public float endScale = 1.25f;
        [Tooltip("Startpunkt auf dem Bildschirm. (0, 0) ist links unten, (1, 1) rechts oben und (0.5, 0.5) die Mitte.")]
        public Vector2 startScreenPosition = new Vector2(0.5f, 0.5f);
        [Range(0.1f, 0.8f), Tooltip("Deckkraft der eingeblendeten Karte.")]
        public float opacity = 0.68f;
        [Min(0f), Tooltip("Zeit bei voller Deckkraft in Sekunden. Die Größe verändert sich dabei weiter.")]
        public float holdSeconds = 0.65f;
        [Min(0f), Tooltip("Dauer des Ausblendens in Sekunden.")]
        public float fadeOutSeconds = 0.22f;
        [Range(0f, 15f), Tooltip("Aufwärtsbewegung während des Ausblendens in Prozent der Bildschirmhöhe. 0 schaltet sie aus.")]
        public float fadeOutRisePercent = 2f;
    }

    private sealed class Activation
    {
        public long Sequence;
        public DeckCard Card;
        public Figure Figure;
        public FieldCard Field;
        public string Title, Description;
        public Sprite Artwork;
        public SpecialMoveController.ActiveSide Owner;
    }

    [Header("Presentation only")]
    [SerializeField, Range(10, 150)] private int maxLogEntries = 80;
    private OverlaySettings _overlaySettings;

    private static EffectFeedbackUI _instance;
    private readonly Queue<Activation> _incoming = new Queue<Activation>();
    private readonly Queue<Activation> _previews = new Queue<Activation>();
    private readonly List<GameObject> _rows = new List<GameObject>();
    private readonly Dictionary<DeckCard, DeckCardDisplay> _templates = new Dictionary<DeckCard, DeckCardDisplay>();
    private RectTransform _root, _panel, _content, _cardArea, _activeCard;
    private CanvasGroup _overlayGroup, _logBody;
    private ScrollRect _scroll;
    private TMP_Text _caption, _logTitle;
    private TMP_FontAsset _font;
    private Material _labelMaterial;
    private InformationBoardHandler _informationBoard;
    private long _sequence;
    private float _previewAge, _previewDuration, _fadeInDuration, _fadeOutDuration;
    private Vector2 _parentSize;

    private static readonly Vector2 PreviewSize = new Vector2(330, 420);
    private static readonly Color Gold = new Color(0.76f, 0.65f, 0.4f, 1f);
    private static readonly Color TextColor = new Color(0.94f, 0.9f, 0.79f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticReference() => _instance = null;

    public static void EnsureCreated()
    {
        if (_instance) return;
        var canvas = GameObject.Find("GUI-Canvas-P1");
        if (!canvas || !canvas.GetComponent<Canvas>()) return;
        var root = new GameObject("EffectFeedback", typeof(RectTransform));
        root.transform.SetParent(canvas.transform, false);
        root.layer = canvas.layer;
        root.AddComponent<EffectFeedbackUI>();
    }

    public static void Record(FieldCard source, Figure sourceFigure, SpecialMoveController.ActiveSide owner,
        EffectKind kind, bool isReverse, SpecialMove move, SpecialMoveController.ActiveSide perspective)
    {
        if (!source) return;
        string description = DescribeMove(move, perspective);
        if (description == null) return;
        // Called inside the runner's guarded callback. No UI failure may abort effect processing.
        EnsureCreated();
        if (!_instance) return;
        _instance.AddActivation(source, sourceFigure, owner, kind, isReverse, description);
    }

    private void Awake()
    {
        _instance = this;
        _root = (RectTransform)transform;
        var controller = SpecialMoveController.current;
        _overlaySettings = controller ? controller.CardOverlay : new OverlaySettings();
        var library = GameObject.Find("CardLibrary");
        var templates = library ? library.GetComponentsInChildren<DeckCardDisplay>(true)
            : FindObjectsByType<DeckCardDisplay>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var template in templates)
        {
            if (!template.card) continue;
            _templates.TryAdd(template.card, template);
            if (!_font && template.nameText) _font = template.nameText.font;
        }
        foreach (var handler in FindObjectsByType<InformationBoardHandler>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (!handler.Figure_InfoBoard_Prefab || !handler.Non_Figure_InfoBoard_Prefab || handler.GetComponent<DeckCardDisplay>()) continue;
            _informationBoard = handler;
            var board = handler.Figure_InfoBoard_Prefab.GetComponent<InformationBoard>();
            if (board && board.nameText) _font = board.nameText.font;
            break;
        }
        if (!_font) _font = TMP_Settings.defaultFontAsset;
        if (_font && _font.material)
        {
            _labelMaterial = new Material(_font.material);
            if (_labelMaterial.HasProperty(ShaderUtilities.ID_OutlineWidth))
            {
                _labelMaterial.EnableKeyword(ShaderUtilities.Keyword_Outline);
                _labelMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.20f);
                _labelMaterial.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.07f, 0.05f, 0.03f));
            }
        }
        BuildUI();
        UpdateBounds();
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
        _previews.Clear();
        if (_labelMaterial) Destroy(_labelMaterial);
    }

    private void OnDisable()
    {
        HidePreview();
    }

    private void LateUpdate()
    {
        UpdateBounds();
        while (_incoming.Count > 0)
        {
            var entry = _incoming.Dequeue();
            _previews.Enqueue(entry);
            AddLogRow(entry);
        }
        UpdatePreview();
    }

    private void AddActivation(FieldCard field, Figure figure, SpecialMoveController.ActiveSide owner,
        EffectKind kind, bool reverse, string command)
    {
        DeckCard card = null;
        foreach (var pair in _templates)
        {
            var candidate = pair.Key;
            if (kind == EffectKind.Figure)
            {
                if (candidate.CardType != DeckCardType.Figure) continue;
                bool matches = figure ? candidate.Figure_SO_Data == figure :
                    candidate.Figure_ID == field.connection_to_figure_ID;
                if (!matches) continue;
                card = candidate;
                if (!figure) figure = candidate.Figure_SO_Data;
                break;
            }
            if (candidate.CardType == DeckCardType.Field && candidate.FieldCardData == field)
            {
                card = candidate;
                break;
            }
        }

        string cardName = card ? card.DisplayNameOverride : null;
        if (string.IsNullOrWhiteSpace(cardName)) cardName = figure ? figure.FIGURE_NAME : field.Name;
        if (string.IsNullOrWhiteSpace(cardName)) cardName = field.name;
        string category = kind switch
        {
            EffectKind.Trap => "Falle",
            EffectKind.Figure => "Figuren-Feldeffekt",
            _ => "Feldeffekt"
        };
        var entry = new Activation
        {
            Sequence = ++_sequence, Card = card, Figure = figure, Field = field, Owner = owner,
            Artwork = card && card.ArtworkSprite ? card.ArtworkSprite : figure ? figure.FigurePortraitSprite : field.artwork,
            Title = $"{category} {(reverse ? "beendet" : "aktiviert")} – {cardName}",
            Description = command
        };
        _incoming.Enqueue(entry);
    }

    // Summarize the configured commands, not the net result after targeting, defense or caps.
    private static string DescribeMove(SpecialMove move, SpecialMoveController.ActiveSide perspective)
    {
        if (!move || move.Stats == null) return null;
        var parts = new List<string>();
        foreach (var step in move.Stats)
        {
            if (step == null) continue;
            string stat = step.SPECIALMOVE_CHANGE_STATS_INTEGER switch
            {
                ChangedIntegerStats.Figure_Health or ChangedIntegerStats.Player_Health => "HP",
                ChangedIntegerStats.Figure_Load or ChangedIntegerStats.Player_Load => "Mana",
                ChangedIntegerStats.Attack => "ATK",
                ChangedIntegerStats.Defense => "DEF",
                ChangedIntegerStats.Cost => "Kosten",
                _ => null
            };
            string target = step.SPECIALMOVE_TARGET_SIGN == CardSign.None ? "Basis" : step.SPECIALMOVE_TARGET_SIGN.ToString();
            if (step.SPECIALMOVE_TARGET_PLAYER != TargetedPlayer.None)
            {
                bool targetsP1 = (perspective == SpecialMoveController.ActiveSide.P1) ==
                    (step.SPECIALMOVE_TARGET_PLAYER == TargetedPlayer.Self);
                target = $"{(targetsP1 ? "P1" : "P2")}-{target}";
            }
            int delta = step.SPECIALMOVE_CHANGE_STATS_INTEGER_CHANGE;
            if (stat != null && delta != 0) parts.Add($"{target} {delta:+#;-#} {stat}");
            if (step.SPECIALMOVE_CHANGE_STATS_BOOL == ChangedBoolStats.Gets_Killed) parts.Add($"{target} zerstören");
            if (step.SPECIALMOVE_CHANGE_STATS_BOOL == ChangedBoolStats.Is_Defending)
                parts.Add($"{target} {(step.SPECIALMOVE_CHANGE_STATS_BOOL_CHANGE ? "verteidigen" : "Verteidigung beenden")}");
            if (step.SPECIALMOVE_CHANGE_STATS_STRING == ChangedStringStats.Target_Sign)
                parts.Add($"Ziel {step.SPECIALMOVE_CHANGE_STATS_STRING_CHANGE}");
            if (step.SPECIALMOVE_DECKCARDS_DRAWING > 0) parts.Add($"Deckkarten ziehen ({step.SPECIALMOVE_DECKCARDS_DRAWING})");
            if (step.SPECIALMOVE_POKERCARDS_DRAWING > 0) parts.Add($"Pokerkarten ziehen ({step.SPECIALMOVE_POKERCARDS_DRAWING})");
            if (step.HasFieldDestruction())
            {
                string cards = step.destroyEnemyCards switch
                {
                    FieldDestructionFilter.Artifacts => "Artefakte",
                    FieldDestructionFilter.Traps => "Fallen",
                    _ => "Artefakte/Fallen"
                };
                parts.Add($"Gegnerische {cards} zerstören ({Mathf.Max(1, step.destroyCount)})");
            }
            if (step.HasGraveyardAction())
            {
                string recipient = step.graveyardRecipient == GraveyardRecipient.Self ? "Besitzer" : "Gegner";
                parts.Add(step.graveyardAction == GraveyardAction.ReviveFigure
                    ? $"{recipient} darf eine Figur aus seinem Friedhof wiederbeleben"
                    : $"{recipient} darf eine Karte aus seinem Friedhof auf die Hand nehmen");
            }
        }
        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }

    private void BuildUI()
    {
        // No fullscreen Graphic/Raycaster: only the log's own rectangle accepts pointer input.
        var overlay = Rect("ActivationOverlay", _root);
        _overlayGroup = overlay.gameObject.AddComponent<CanvasGroup>();
        _overlayGroup.alpha = 0f;
        _overlayGroup.interactable = false;
        _overlayGroup.blocksRaycasts = false;
        _cardArea = Rect("Card", overlay);
        _caption = Label("Activation", overlay, 18, TextAlignmentOptions.Center);
        _caption.rectTransform.sizeDelta = new Vector2(420, 44);

        _panel = Rect("EffectLog", _root);
        _panel.anchorMin = _panel.anchorMax = new Vector2(1, 0.5f);
        _panel.pivot = new Vector2(1, 0.5f);
        _logTitle = Label("Effektlog  –", _panel, 18, TextAlignmentOptions.MidlineLeft);
        _logTitle.color = Gold;
        _logTitle.raycastTarget = true;
        Stretch(_logTitle.rectTransform, new Vector2(2, -32), new Vector2(-4, 0), Vector2.up, Vector2.one);
        var toggle = _logTitle.gameObject.AddComponent<Button>();
        toggle.targetGraphic = _logTitle;
        toggle.navigation = new Navigation { mode = Navigation.Mode.None };
        toggle.onClick.AddListener(ToggleLog);

        var body = Rect("LogBody", _panel);
        Stretch(body, Vector2.zero, new Vector2(0, -36), Vector2.zero, Vector2.one);
        _logBody = body.gameObject.AddComponent<CanvasGroup>();
        var viewport = Rect("Viewport", body);
        Stretch(viewport, Vector2.zero, new Vector2(-10, 0), Vector2.zero, Vector2.one);
        viewport.gameObject.AddComponent<RectMask2D>();
        _content = Rect("Entries", viewport);
        _content.anchorMin = new Vector2(0, 1);
        _content.anchorMax = Vector2.one;
        _content.pivot = new Vector2(0.5f, 1);
        _content.sizeDelta = Vector2.zero;
        var layout = _content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 5;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        _content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var barRect = Rect("Scrollbar", body);
        Stretch(barRect, new Vector2(-6, 0), Vector2.zero, new Vector2(1, 0), Vector2.one);
        Image(barRect, Color.clear, true);
        var handle = Rect("Handle", barRect);
        Stretch(handle, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one);
        var handleImage = Image(handle, new Color(Gold.r, Gold.g, Gold.b, 0.6f), true);
        var bar = barRect.gameObject.AddComponent<Scrollbar>();
        bar.handleRect = handle;
        bar.targetGraphic = handleImage;
        bar.direction = Scrollbar.Direction.BottomToTop;
        bar.navigation = new Navigation { mode = Navigation.Mode.None };

        _scroll = body.gameObject.AddComponent<ScrollRect>();
        _scroll.viewport = viewport;
        _scroll.content = _content;
        _scroll.horizontal = false;
        _scroll.movementType = ScrollRect.MovementType.Clamped;
        _scroll.scrollSensitivity = 28;
        _scroll.verticalScrollbar = bar;
        _scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        _panel.gameObject.SetActive(false);
    }

    private void ToggleLog()
    {
        bool expand = !_logBody.interactable;
        _scroll.StopMovement();
        _logBody.interactable = expand;
        _logBody.blocksRaycasts = expand;
        _logBody.alpha = expand ? 1f : 0f;
        _logTitle.text = expand ? "Effektlog  –" : "Effektlog  +";
    }

    private void AddLogRow(Activation entry)
    {
        if (_rows.Count == 0) _panel.gameObject.SetActive(true);
        float previousOffset = _content.anchoredPosition.y;
        bool atTop = previousOffset <= 1f;
        var row = Rect($"Effect_{entry.Sequence}", _content);
        row.SetAsFirstSibling();
        Image(row, Color.clear, true); // Only occupied rows receive clicks or scroll gestures.
        var button = row.gameObject.AddComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => OpenInformation(entry));

        var thumbnail = Rect("Kartenminiatur", row);
        thumbnail.anchorMin = thumbnail.anchorMax = new Vector2(0, 0.5f);
        Place(thumbnail, new Vector2(25, 0), new Vector2(48, 66));
        CreateCardView(entry, thumbnail, new Vector2(48, 66), true);

        // Measure wrapped text at the actual row width. Top-anchored boxes extend downwards.
        const float textLeft = 56;
        float textWidth = Mathf.Max(1, _scroll.viewport.rect.width - textLeft - 4);
        var headline = Label(entry.Title, row, 18, TextAlignmentOptions.TopLeft);
        headline.fontStyle = FontStyles.Bold;
        float titleHeight = Mathf.Ceil(headline.GetPreferredValues(entry.Title, textWidth, Mathf.Infinity).y) + 3;
        Stretch(headline.rectTransform, new Vector2(textLeft, -4 - titleHeight), new Vector2(-4, -4), Vector2.up, Vector2.one);
        button.targetGraphic = headline;
        var colors = button.colors;
        colors.highlightedColor = Gold;
        button.colors = colors;

        var detail = Label($"{entry.Owner} · {entry.Description}", row, 15, TextAlignmentOptions.TopLeft);
        float detailHeight = Mathf.Ceil(detail.GetPreferredValues(detail.text, textWidth, Mathf.Infinity).y) + 3;
        float detailTop = -6 - titleHeight;
        Stretch(detail.rectTransform, new Vector2(textLeft, detailTop - detailHeight), new Vector2(-4, detailTop), Vector2.up, Vector2.one);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = Mathf.Max(70, -detailTop + detailHeight + 4);

        _rows.Insert(0, row.gameObject);
        while (_rows.Count > Mathf.Clamp(maxLogEntries, 10, 150))
        {
            int last = _rows.Count - 1;
            _rows[last].SetActive(false); // Exclude immediately; Destroy is deferred until frame end.
            Destroy(_rows[last]);
            _rows.RemoveAt(last);
        }
        LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
        if (atTop) _scroll.verticalNormalizedPosition = 1;
        else _content.anchoredPosition = new Vector2(0, Mathf.Min(previousOffset + row.rect.height + 5,
            Mathf.Max(0, _content.rect.height - _scroll.viewport.rect.height)));
    }

    private void OpenInformation(Activation entry)
    {
        var handler = _informationBoard ? _informationBoard : InformationBoardHandler.current;
        if (handler) handler.ShowCardData(entry.Card, entry.Figure, entry.Field);
    }

    private void UpdatePreview()
    {
        bool hadCard = _activeCard != null;
        if (hadCard)
        {
            _previewAge += PreviewTimeStep();
            if (_previewAge >= _previewDuration) HidePreview();
        }
        if (!_activeCard)
        {
            if (_previews.Count == 0) return;
            BeginNextPreview(hadCard || _previews.Count > 1);
        }

        float entrance = _fadeInDuration > 0f ? Mathf.SmoothStep(0f, 1f, _previewAge / _fadeInDuration) : 1f;
        float exitAge = _previewAge - (_previewDuration - _fadeOutDuration);
        float exit = _fadeOutDuration > 0f ? Mathf.SmoothStep(0f, 1f, exitAge / _fadeOutDuration) : 0f;
        float motion = _previewDuration > 0f ? Mathf.SmoothStep(0f, 1f, _previewAge / _previewDuration) : 1f;
        _overlayGroup.alpha = _overlaySettings.opacity * entrance * (1f - exit);
        PositionPreview(motion, entrance, exit);
    }

    private void BeginNextPreview(bool inChain)
    {
        Activation entry = _previews.Dequeue();
        _cardArea.localScale = Vector3.one;
        _activeCard = CreateCardView(entry, _cardArea, PreviewSize, false);
        _caption.text = entry.Title;

        _fadeInDuration = _overlaySettings.fadeInSeconds;
        _fadeOutDuration = _overlaySettings.fadeOutSeconds;
        float hold = _overlaySettings.holdSeconds;
        if (inChain)
        {
            _fadeInDuration = Mathf.Min(_fadeInDuration * 0.5f, 0.1f);
            hold = Mathf.Min(hold * 0.5f, 0.18f);
            _fadeOutDuration = Mathf.Min(_fadeOutDuration * 0.5f, 0.1f);
        }
        _previewDuration = _fadeInDuration + hold + _fadeOutDuration;
        // Sample the first frame inside the fade, even if a burst leaves only one frame for this card.
        _previewAge = Mathf.Min(PreviewTimeStep() * 0.5f, _fadeInDuration);
    }

    private float PreviewTimeStep()
    {
        if (_previews.Count == 0) return Time.unscaledDeltaTime;
        // A successor speeds up the existing timeline, preserving its scale and fade phase.
        float slotSeconds = Mathf.Min(0.12f, 0.4f / _previews.Count);
        return Time.unscaledDeltaTime * Mathf.Max(1f, _previewDuration / slotSeconds);
    }

    private void PositionPreview(float motion, float entrance, float exit)
    {
        float scale = Mathf.Lerp(_overlaySettings.startScale, _overlaySettings.endScale, motion);
        _cardArea.localScale = Vector3.one * scale;
        Vector2 halfCard = PreviewSize * (0.5f * scale);
        Vector2 halfScreen = _root.rect.size * 0.5f;
        Vector2 halfCaption = _caption.rectTransform.sizeDelta * 0.5f;
        const float captionGap = 6f;

        Vector2 start = _overlaySettings.startScreenPosition;
        Vector2 startOffset = new Vector2(Mathf.Lerp(-halfScreen.x, halfScreen.x, start.x),
            Mathf.Lerp(-halfScreen.y, halfScreen.y, start.y));
        // Constrain the start once geometrically so the growing card follows a smooth path.
        Vector2 halfStartCard = PreviewSize * (0.5f * _overlaySettings.startScale);
        float roomX = Mathf.Min(Mathf.Abs(halfScreen.x - halfStartCard.x), Mathf.Max(0f, halfScreen.x - halfCaption.x));
        float roomY = Mathf.Abs(halfScreen.y - halfStartCard.y);
        startOffset.x = Mathf.Clamp(startOffset.x, -roomX, roomX);
        startOffset.y = Mathf.Clamp(startOffset.y, Mathf.Min(0f, -roomY + captionGap + 2f * halfCaption.y), roomY);
        Vector2 offset = startOffset * (1f - entrance);
        float rise = _root.rect.height * (_overlaySettings.fadeOutRisePercent / 100f);
        offset.y += rise * exit;
        _cardArea.anchoredPosition = offset;
        float captionY = Mathf.Max(offset.y - halfCard.y - captionGap - halfCaption.y, -halfScreen.y + halfCaption.y);
        _caption.rectTransform.anchoredPosition = new Vector2(offset.x, captionY);
    }

    private void HidePreview()
    {
        if (_overlayGroup) _overlayGroup.alpha = 0f;
        if (!_activeCard) return;
        _activeCard.gameObject.SetActive(false);
        Destroy(_activeCard.gameObject);
        _activeCard = null;
    }

    private RectTransform CreateCardView(Activation entry, RectTransform parent, Vector2 limit, bool thumbnail)
    {
        RectTransform view = null;
        if (entry.Card && _templates.TryGetValue(entry.Card, out var template))
            view = EffectCardPreview.Create(template, entry.Card, parent, thumbnail);
        if (!view)
        {
            view = Rect("Karte", parent);
            Place(view, Vector2.zero, new Vector2(270, 390));
            Image(view, Gold, false);
            var inset = Rect("Artwork", view);
            Stretch(inset, new Vector2(6, 6), new Vector2(-6, -6), Vector2.zero, Vector2.one);
            var art = Image(inset, Color.white, false);
            art.sprite = entry.Artwork;
            art.preserveAspect = true;
        }
        Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, view);
        float scale = Mathf.Min(limit.x / Mathf.Max(1, bounds.size.x), limit.y / Mathf.Max(1, bounds.size.y));
        view.localScale = Vector3.one * scale;
        view.anchoredPosition -= (Vector2)bounds.center * scale;
        return view;
    }

    private void UpdateBounds()
    {
        var parent = _root.parent as RectTransform;
        if (!parent || parent.rect.size == _parentSize) return;
        _parentSize = parent.rect.size;
        float scale = Mathf.Max(0.01f, Mathf.Min(_parentSize.x / 1600, _parentSize.y / 900));
        _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0.5f, 0.5f);
        _root.anchoredPosition = Vector2.zero;
        _root.sizeDelta = _parentSize / scale;
        _root.localScale = Vector3.one * scale;
        // Keep the log clear of the top and bottom edges.
        _panel.sizeDelta = new Vector2(Mathf.Min(280, _root.rect.width * 0.185f), Mathf.Min(470, _root.rect.height * 0.54f));
        _panel.anchoredPosition = new Vector2(-16, 0);
    }

    private RectTransform Rect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.gameObject.layer = gameObject.layer;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        return rect;
    }

    private static Image Image(RectTransform rect, Color color, bool raycast)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    private TMP_Text Label(string value, Transform parent, float size, TextAlignmentOptions alignment)
    {
        var text = Rect("Text", parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = _font;
        if (_labelMaterial) text.fontSharedMaterial = _labelMaterial;
        text.text = value;
        text.fontSize = size;
        text.color = TextColor;
        text.alignment = alignment;
        text.richText = false;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.overflowMode = TextOverflowModes.Ellipsis;
        text.raycastTarget = false;
        return text;
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect, Vector2 min, Vector2 max, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = min;
        rect.offsetMax = max;
    }
}
