using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using System.Collections;
using System;

namespace TCG
{
    /// <summary>
    /// DeckCard UI (finale Version mit Mirror-Sync und FlightLayer-Fix):
    /// - Anzeige/Preview (Figure/Spell)
    /// - Klick -> animierter Flug (eigener Canvas) zum GAME-GUI-Central-Point (Offset via CardFlightConfig)
    /// - Auswahlzauber starten bei Ankunft, andere Karten am konfigurierten Punkt des Shrinks.
    /// - Danach: Karte wandert in konfigurierten Graveyard (P1 oder P2)
    /// - Hand-Reflow beim Verlassen der Hand
    /// - Mirror: identischer "Ghost"-Flug ohne Cast, per SiblingIndex-Matching
    ///
    /// NEU (Pragmatischer Bot-Fix):
    /// - Bot-Karten im Flug werden grundsätzlich verdeckt gezeigt (BackFrame),
    ///   damit es keinen visuellen Mismatch mehr geben kann.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public class DeckCardDisplay : MonoBehaviour, IPointerClickHandler, IPointerDownHandler, IPointerUpHandler
    {
        // ---------------- Mirror Relay ----------------
        /// <summary>
        /// Wird ausgelöst, wenn eine Karte visuell gespielt wird (vor dem eigentlichen Flug).
        /// Argumente: Source-Hand (Parent der Karte), SiblingIndex in dieser Hand.
        /// </summary>
        public static event System.Action<RectTransform, int> OnCardPlayedVisual;

        #region Inspector: Data & UI
        [Header("Data")]
        [SerializeField] public DeckCard card;

        public bool containsFigure;
        public bool containsField;
        public bool containsSpell;
        public bool containsTrap;

        [Header("UI References")]
        [SerializeField] public Image artworkImage;
        [SerializeField] public TextMeshProUGUI nameText;
        [SerializeField] public TextMeshProUGUI typeText;
        [SerializeField] public TextMeshProUGUI costText;
        [SerializeField] public TextMeshProUGUI costText_upside;
        [SerializeField] public TextMeshProUGUI descriptionText;
        [SerializeField] public TextMeshProUGUI variantText;

        [SerializeField] public Image costFrame;
        [SerializeField] public Image TypeImage;

        [Header("Figure Preview (optional)")]
        [SerializeField] public GameObject figureInfoRoot;
        [SerializeField] public TextMeshProUGUI atkText;
        [SerializeField] public TextMeshProUGUI defText;

        [Header("Spell Preview (optional)")]
        [SerializeField] public GameObject spellInfoRoot;
        [SerializeField] public TextMeshProUGUI spellTitleText;

        [Header("Interactivity")]
        [SerializeField] public Button button;
        [SerializeField] private RectTransform handFrame;

        [Header("Casting (Services)")]
        [SerializeField] public SpellCaster spellCaster;
        [SerializeField] public FigureCaster figureCaster;
        #endregion

        #region Inspector: After Use
        [Header("After Use")]
        [Tooltip("Wenn true, wandert die Karte nach Benutzung in den Graveyard.")]
        [SerializeField] private bool moveToGraveyard = true;

        [Tooltip("Zusätzliche Wartezeit nach Cast (meist 0, da Cast in Shrink-Phase erfolgt).")]
        [SerializeField] private float removeDelay = 0f;

        [Header("Deck")]
        [SerializeField] private PlayerDeck deck;
        #endregion

        #region Inspector: Flight
        [Header("Flight Config (Scene)")]
        [Tooltip("Wenn leer, wird CardFlightConfig.Instance verwendet.")]
        [SerializeField] private CardFlightConfig flightConfig;

        [Header("Flight Layer (optional)")]
        [Tooltip("Ebene im selben Canvas, in die die Karte vor dem Flug umparentet wird. Verhindert Layout-Glitches.")]
        [SerializeField] private RectTransform flightLayer; // Optional; Fallbacks siehe Awake()

        [Header("Mirror Flight Rotation")]
        [SerializeField] private bool mirrorRotateDuringFlight = true;

        // Für UI-Karten ist Z=180° meist korrekt (auf dem Kopf).
        // Wenn du horizontal spiegeln willst: Y=180°.
        [SerializeField] private Vector3 mirrorRotationEuler = new Vector3(0f, 0f, 180f);

        // Optional: sanftes Drehen in die Zielrotation
        [SerializeField] private bool mirrorRotateAnimate = false;
        #endregion

        #region Runtime
        private RectTransform rt;
        private CanvasGroup cg;
        private LayoutElement layoutElement; // zum ignoreLayout setzen
        private bool consumedOrPending;
        private bool isFlying;
        private static readonly System.Collections.Generic.HashSet<DeckCardDisplay> gameplayFlights = new();
        internal static bool HasGameplayFlight => gameplayFlights.Count > 0;
        private bool flightHiddenForSelection;
        private HandCardGlow handGlow;
        internal bool IsPressed { get; private set; }
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) IsPressed = true;
        }
        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) IsPressed = false;
        }
        private void OnDisable() { IsPressed = false; gameplayFlights.Remove(this); }

        internal void ShowHandFeedback(RectTransform hand)
        {
            if (!button) return;
            handGlow = HandCardGlow.Attach(this, hand, handFrame ? handFrame : (RectTransform)button.transform);
        }

        // Caches für PrepareForFlight()
        private Canvas parentCanvas;
        private Camera uiCam;
        private Vector2 cachedScreenPos;

        private Quaternion _mirrorPrevRot;
        private bool _mirrorRotApplied;
        #endregion

        #region Unity
        private void Awake()
        {
            rt = GetComponent<RectTransform>();

            cg = GetComponent<CanvasGroup>();
            if (!cg) cg = gameObject.AddComponent<CanvasGroup>(); // Guard

            layoutElement = GetComponent<LayoutElement>();
            if (!spellCaster) spellCaster = FindObjectOfType<SpellCaster>(true);
            if (!figureCaster) figureCaster = FindObjectOfType<FigureCaster>(true);
            if (!deck) deck = PlayerDeck.current ?? GameObject.Find("P1-Deck")?.GetComponent<PlayerDeck>();
            if (!flightConfig) flightConfig = CardFlightConfig.Instance;

            // FlightLayer-Fallbacks:
            if (!flightLayer)
            {
                var flyGO = GameObject.Find("P1-Hand-FlyLayer");
                if (flyGO) flightLayer = flyGO.transform as RectTransform;
            }
            if (!flightLayer)
            {
                // Root des eigenen Canvas als letzte Option
                var canvas = GetComponentInParent<Canvas>();
                if (canvas) flightLayer = canvas.transform as RectTransform;
            }

            RefreshUI();
        }

        private void OnEnable() => RefreshUI();

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (!rt) rt = GetComponent<RectTransform>();
            if (!cg) cg = GetComponent<CanvasGroup>();
            if (!layoutElement) layoutElement = GetComponent<LayoutElement>();
            RefreshUI();
        }
#endif
        #endregion

        #region UI & Data
        public void SetCard(DeckCard newCard)
        {
            card = newCard;
            RefreshUI();
        }

        private void RefreshUI()
        {
            if (card == null)
            {
                SetVisible(figureInfoRoot, false);
                SetVisible(spellInfoRoot, false);
                SafeSet(nameText, "<no card>");
                SafeSet(typeText, "-");
                SafeSet(costText, "-");
                SafeSet(costText_upside, "-");
                SafeSet(descriptionText, "");
                if (artworkImage) artworkImage.sprite = null;
                SetInteractable(false);
                return;
            }

            // Basisdaten
            SafeSet(nameText, string.IsNullOrEmpty(card.DisplayNameOverride) ? card.name : card.DisplayNameOverride);
            SafeSet(typeText, card.CardType.ToString());
            SafeSet(costText, card.PlayerLoadCost.ToString());
            SafeSet(costText_upside, card.PlayerLoadCost.ToString());
            SafeSet(descriptionText, card.Description);
            SafeSet(variantText, card.CardVariant);
            if (artworkImage) artworkImage.sprite = card.ArtworkSprite;

            // Info-Blöcke
            SetVisible(figureInfoRoot, card.IsFigure);
            SetVisible(spellInfoRoot, card.IsSpell);

            if (card.IsFigure)
            {
                var disp = ResolveDisplayFigureForPreview(card);
                if (disp != null)
                {
                    int atk = (disp.FIGURE != null) ? disp.FIGURE.FIGURE_ATK : disp.FIGURE_ATK;
                    int def = (disp.FIGURE != null) ? disp.FIGURE.FIGURE_DEF : disp.FIGURE_DEF;
                    SafeSet(atkText, atk.ToString());
                    SafeSet(defText, def.ToString());
                }
            }

            if (card.IsSpell && card.SpecialMoveData != null)
            {
                SafeSet(spellTitleText, card.SpecialMoveData.name);
            }

            SetInteractable(true);
        }

        private Display_Figure ResolveDisplayFigureForPreview(DeckCard c)
        {
            if (c == null || !c.IsFigure) return null;

            var lib = GameObject.Find("Figure-Library");
            if (lib)
            {
                var child = lib.transform.Find(c.Figure_ID);
                if (child) return child.GetComponent<Display_Figure>();
            }
            if (c.FigurePrefab) return c.FigurePrefab.GetComponent<Display_Figure>();
            return null;
        }
        #endregion

        #region Input über OnPointer (ausgesetzt, jetzt über Button)
        public void OnPointerClick(PointerEventData eventData)
        {
            //PlaySelfFlightAndNotifyMirror();
            //Über Button
        }
        #endregion

        #region Public API (Self & Mirror)
        /// <summary>
        /// Startet den eigenen Flug inkl. Cast und benachrichtigt Mirror per Event (SiblingIndex).
        /// </summary>
        public void PlaySelfFlightAndNotifyMirror()
        {
            if (!rt || !rt.parent) return;
            var handName = rt.parent.name;
            if (handName != "P1-Hand" && handName != "P2-Hand") return;
            var owner = handName == "P1-Hand" ? SpecialMoveController.ActiveSide.P1 : SpecialMoveController.ActiveSide.P2;
            var state = GetPlayState(owner);
            if (state == PlayState.InsufficientMana)
                Messagebox.current?.ShowMessageBox("Not enough Mana for this.");
            if (state == PlayState.Ready)
                StartCoroutine(PlaySelfAndNotifyCoroutine(owner));
        }

        internal enum PlayState { Unavailable, InsufficientMana, Ready }

        internal PlayState GetPlayState(SpecialMoveController.ActiveSide owner)
        {
            if (ArcaneSiegeController.IsBusy || !isActiveAndEnabled || !card || consumedOrPending || isFlying || !button || !button.interactable)
                return PlayState.Unavailable;

            bool p1 = owner == SpecialMoveController.ActiveSide.P1;
            if (p1 && (!button.isActiveAndEnabled || !button.IsInteractable() || !cg.blocksRaycasts ||
                       !TurnManager.current || !TurnManager.current.CanUseP1Hand))
                return PlayState.Unavailable;

            // The bot calls this entry point directly from its non-interactive hand.
            var bases = PlayerBaseController.current;
            if (!HasCastService(p1) || !bases || !LoadPaySystem.current) return PlayState.Unavailable;
            var payer = p1 ? bases.P1_Base_P1_View : bases.P2_Base_P2_View;
            if (!payer || !payer.TryGetComponent(out Display_Figure stats)) return PlayState.Unavailable;
            return stats.FIGURE_LOAD >= card.PlayerLoadCost ? PlayState.Ready : PlayState.InsufficientMana;
        }

        private bool HasCastService(bool p1)
        {
            if (card.FieldCardData)
            {
                if (p1) return FieldCardController.instance && (card.FieldCardData.used_as_trap || FieldCaster.instance);
                return FieldCardController_P2.instance && (card.FieldCardData.used_as_trap || FieldCaster_P2.instance);
            }
            return (spellCaster && spellCaster.CanCast(card)) ||
                   (figureCaster && figureCaster.CanCast(card) && card.Figure_SO_Data);
        }

        /// <summary>
        /// Startet auf der Mirror-Karte nur den visuellen Flug (kein Cast).
        /// NEU: Bot/Mirror-Flug wird grundsätzlich verdeckt gezeigt (BackFrame).
        /// </summary>
        public void PlayMirrorGhostFlight(string graveyardName = "P2-Graveyard", bool alsoDustAndShake = true)
        {
            if (consumedOrPending || isFlying) return;
            isFlying = true;

            // --- Pragmatischer Bot-Fix: IMMER verdeckt fliegen ---
            EnsureBackVisible();

            PrepareForFlight();
            StartCoroutine(FlyRoutine(
                castOwner: null,
                graveyardNameOverride: graveyardName,
                alsoDustAndShake: alsoDustAndShake
            ));
        }

        public void InjectDeck(PlayerDeck owner)
        {
            if (owner == null) return;
            this.deck = owner;
        }

        internal void HideForSelection()
        {
            HideFlightView();
            var twin = GetComponent<MirroredTwin>();
            if (twin && twin.Other && twin.Other.TryGetComponent(out DeckCardDisplay mirror))
                mirror.HideFlightView();
        }

        private void HideFlightView()
        {
            if (!isFlying) return;
            flightHiddenForSelection = true;
            if (cg) cg.alpha = 0f;
        }

        private void ApplyMirrorFlightRotation(bool enable)
        {
            var visual = FrontOf(transform);
            if (!visual) return;

            if (enable)
            {
                if (_mirrorRotApplied) return;
                _mirrorPrevRot = visual.localRotation;

                if (mirrorRotateAnimate)
                {
                    LeanTween.rotateLocal(visual.gameObject, mirrorRotationEuler,
                            Mathf.Max(0.05f, (flightConfig ? flightConfig.moveUpTime : 0.15f)))
                        .setEase(LeanTweenType.easeOutQuad);
                }
                else
                {
                    visual.localRotation = Quaternion.Euler(mirrorRotationEuler);
                }

                _mirrorRotApplied = true;
            }
            else
            {
                if (!_mirrorRotApplied) return;

                if (mirrorRotateAnimate)
                {
                    LeanTween.rotateLocal(visual.gameObject, _mirrorPrevRot.eulerAngles, 0.12f)
                        .setEase(LeanTweenType.easeInQuad);
                }
                else
                {
                    visual.localRotation = _mirrorPrevRot;
                }

                _mirrorRotApplied = false;
            }
        }

        internal static Transform FrontOf(Transform root)
        {
            var current = root.Find("Visual_v2");
            return current ? current : root.Find("Visual");
        }

        internal static void SetFace(Transform root, bool faceUp)
        {
            var front = FrontOf(root);
            var back = root.Find("BackFrame");
            if (front) front.gameObject.SetActive(faceUp);
            if (back) back.gameObject.SetActive(!faceUp);
        }

        private void EnsureBackVisible()
        {
            SetFace(transform, false);
            ApplyMirrorFlightRotation(false);
        }

        #endregion

        #region Flow
        private IEnumerator PlaySelfAndNotifyCoroutine(SpecialMoveController.ActiveSide owner)
        {
            gameplayFlights.Add(this);
            try
            {
            int cost = card.PlayerLoadCost;
            bool p1 = owner == SpecialMoveController.ActiveSide.P1;
            var bases = PlayerBaseController.current;
            LoadPaySystem.current.PayLoad(p1 ? bases.P1_Base_P1_View : bases.P2_Base_P2_View, cost);
            LoadPaySystem.current.PayLoad(p1 ? bases.P1_Base_P2_View : bases.P2_Base_P1_View, cost);

            // Interaktion sperren
            consumedOrPending = true;
            isFlying = true;
            SetInteractable(false);
            if (cg) cg.blocksRaycasts = false;

            // NEU (optional, aber empfohlen): Wenn diese Karte aus Bot-Hand kommt, Flug verdecken.
            // Dein Setup: Bot = "P2-Hand"
            if (!p1)
                EnsureBackVisible();
            else
                SetFace(transform, true);

            // Mirror informieren: von welcher Hand + Index?
            var hand = rt.parent as RectTransform;
            int idx = rt.GetSiblingIndex();
            OnCardPlayedVisual?.Invoke(hand, idx);

            PrepareForFlight();

            // The original lands on its owner's side, the relay handles the mirrored view.
            yield return StartCoroutine(FlyRoutine(
                castOwner: owner,
                graveyardNameOverride: owner == SpecialMoveController.ActiveSide.P1 ? "P1-Graveyard" : "P2-Graveyard",
                alsoDustAndShake: true
            ));
            }
            finally { gameplayFlights.Remove(this); }
        }

        /// <summary>
        /// Zieht alle Vorbereitungen für einen stabilen Flug:
        /// - Layout-Einfluss abschalten
        /// - FlightLayer-Reparent (im selben Canvas)
        /// - Start-AnchoredPosition im neuen Parent korrekt setzen
        /// </summary>
        private void PrepareForFlight()
        {
            if (handGlow) handGlow.gameObject.SetActive(false);
            if (TryGetComponent(out CardHoverLift hover) && hover.isActiveAndEnabled) hover.ReleaseForFlight();
            if (deck) deck.CancelLayoutTween(rt);
            if (!layoutElement) layoutElement = gameObject.AddComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;

            parentCanvas = GetComponentInParent<Canvas>();
            uiCam = parentCanvas ? parentCanvas.worldCamera : null;

            cachedScreenPos = RectTransformUtility.WorldToScreenPoint(uiCam, rt.position);

            if (flightLayer != null && rt.parent != flightLayer)
            {
                var previousParent = rt.parent;
                rt.SetParent(flightLayer, worldPositionStays: true);

                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    flightLayer, cachedScreenPos, uiCam, out var local))
                {
                    rt.anchoredPosition = local;
                }
                if (deck) deck.ReflowAfterDeparture(previousParent);
            }

            SetInteractable(false);
            if (cg)
            {
                cg.alpha = 1f;
                cg.blocksRaycasts = false;
            }
        }

        /// <summary>
        /// Kern-Flugroutine für Self- oder Ghost-Flight.
        /// Nur das Original trägt den beim Ausspielen ermittelten Besitzer und führt den Cast aus.
        /// </summary>
        private IEnumerator FlyRoutine(SpecialMoveController.ActiveSide? castOwner, string graveyardNameOverride, bool alsoDustAndShake)
        {
            if (castOwner.HasValue) AudioManager.Instance?.PlaySFX2D("Play_Card");

            if (!flightConfig) flightConfig = CardFlightConfig.Instance;
            bool selectionSpell = IsSelectionSpell();
            bool castOnImpact = castOwner.HasValue && selectionSpell;
            if (!flightConfig && !selectionSpell)
            {
                Debug.LogWarning("[DeckCardDisplay] Kein CardFlightConfig gefunden.");
                if (castOwner.HasValue)
                    yield return StartCoroutine(CastAndWait(castOwner.Value));
                if (moveToGraveyard) MoveToGraveyard(graveyardNameOverride);
                isFlying = false;
                yield break;
            }

            Vector2 targetAP = flightConfig ? flightConfig.ResolveTargetAnchoredPosForCard(rt) : Vector2.zero;
            float scaleUp = flightConfig ? flightConfig.scaleUp : CardFlightConfig.DefaultScaleUp;
            float hold = flightConfig ? flightConfig.holdTime : CardFlightConfig.DefaultHoldTime;

            Vector2 startAP = rt.anchoredPosition;
            Vector3 startScale = rt.localScale;
            float startAlpha = cg ? cg.alpha : 1f;
            Vector2 travel = targetAP - startAP;
            float arcHeight = flightConfig ? flightConfig.arcHeightByDistance : 0.10f;
            Vector2 arc = Vector2.ClampMagnitude(new Vector2(-travel.y, travel.x) * arcHeight, 48f);
            Quaternion launchRotation = rt.localRotation;

            // -------- Phase 1: Move + ScaleUp --------
            float t1 = Mathf.Max(0.01f, flightConfig ? flightConfig.moveUpTime : CardFlightConfig.DefaultMoveUpTime);
            float t = 0f;
            while (t < t1)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / t1);
                float remaining = 1f - p;
                float e = 1f - remaining * remaining * remaining;
                float bend = 4f * e * (1f - e);
                rt.anchoredPosition = Vector2.LerpUnclamped(startAP, targetAP, e) + arc * bend;
                rt.localRotation = launchRotation * Quaternion.Euler(0f, 0f, -Mathf.Clamp(arc.x * 0.16f, -7f, 7f) * bend);
                float lift = e + 1.1f * p * remaining * remaining;
                rt.localScale = Vector3.LerpUnclamped(startScale, startScale * scaleUp, lift);
                yield return null;
            }
            rt.anchoredPosition = targetAP;
            rt.localRotation = launchRotation;
            rt.localScale = startScale * scaleUp;

            if (hold > 0f)
                yield return new WaitForSecondsRealtime(hold);

            // -------- Phase 2: Shrink + FadeOut --------
            float t2 = Mathf.Max(0.01f, flightConfig ? flightConfig.shrinkTime : CardFlightConfig.DefaultShrinkTime);
            t = 0f;

            Vector3 shrinkTargetScale = startScale * 0.6f;
            float castAt = flightConfig ? Mathf.Clamp01(flightConfig.castTriggerAt) : 1f;
            bool castFired = false;

            while (t < t2)
            {
                t += Time.unscaledDeltaTime;
                float p = Mathf.Clamp01(t / t2);

                if (castOwner.HasValue && !castOnImpact && !castFired && p >= castAt)
                {
                    castFired = true;
                    if (alsoDustAndShake && moveToGraveyard) PlayDustAnimationAndShake();
                    yield return StartCoroutine(CastAndWait(castOwner.Value));
                }

                float e = p * p; // easeInQuad
                rt.localScale = Vector3.LerpUnclamped(startScale * scaleUp, shrinkTargetScale, e);
                if (cg && !flightHiddenForSelection) cg.alpha = Mathf.Lerp(startAlpha, 0f, e);
                rt.anchoredPosition = targetAP;
                yield return null;
            }
            if (cg) cg.alpha = 0f;

            // Selection starts at the table impact, after the hold and the complete landing animation.
            if (castOnImpact)
            {
                if (alsoDustAndShake) PlayDustAnimationAndShake();
                yield return StartCoroutine(CastAndWait(castOwner.Value));
            }
            if (moveToGraveyard)
            {
                MoveToGraveyard(graveyardNameOverride);
                if (alsoDustAndShake && !castOwner.HasValue) PlayDustAnimationAndShake();
            }

            if (flightConfig && !flightConfig.keepInvisibleInGraveyard && cg && (moveToGraveyard || !flightHiddenForSelection))
            {
                cg.alpha = 1f;
                rt.localScale = startScale;
            }

            isFlying = false;
        }

        private bool IsSelectionSpell()
        {
            if (!card || !card.IsSpell) return false;
            foreach (var step in card.SpecialMoveData.EffectSteps())
                if (step.HasCardSelection()) return true;
            return false;
        }

        private IEnumerator CastAndWait(SpecialMoveController.ActiveSide owner)
        {
            yield return StartCoroutine(CastNow(owner));
            if (removeDelay > 0f) yield return new WaitForSeconds(removeDelay);
        }

        public int SelectedSlotIndex = 0; // <- dieser Wert muss vor dem Cast gesetzt werden (0,1,2)

        private int GetAutoSlotIndexForP1()
        {
            var root = GameObject.Find("Game-Canvas/FieldEffects_P1");
            if (!root)
            {
                Debug.LogWarning("[DeckCardDisplay] GetAutoSlotIndexForP1: 'Game-Canvas/FieldEffects_P1' nicht gefunden. Fallback Slot 0.");
                return 0;
            }

            int activeCount = 0;
            for (int i = 0; i < root.transform.childCount; i++)
            {
                var child = root.transform.GetChild(i);
                if (child.gameObject.activeInHierarchy)
                    activeCount++;
            }

            if (activeCount <= 0) return 0;
            if (activeCount == 1) return 1;
            if (activeCount == 2) return 2;
            return 0;
        }

        private int GetAutoSlotIndexForP2()
        {
            var root = GameObject.Find("Game-Canvas/FieldEffects_P2");
            if (!root)
            {
                Debug.LogWarning("[DeckCardDisplay] GetAutoSlotIndexForP2: 'Game-Canvas/FieldEffects_P2' nicht gefunden. Fallback Slot 0.");
                return 0;
            }

            int activeCount = 0;
            for (int i = 0; i < root.transform.childCount; i++)
            {
                var child = root.transform.GetChild(i);
                if (child.gameObject.activeInHierarchy)
                    activeCount++;
            }

            if (activeCount <= 0) return 0;
            if (activeCount == 1) return 1;
            if (activeCount == 2) return 2;
            return 0;
        }

        private IEnumerator CastNow(SpecialMoveController.ActiveSide owner)
        {
            AudioManager.Instance?.PlaySFX2D("Landing_Card");

            bool isFieldCard = (card != null && card.FieldCardData != null && !card.FieldCardData.used_as_trap);
            bool isTrapCard = (card != null && card.FieldCardData != null && card.FieldCardData.used_as_trap);

            if (isFieldCard)
            {
                if (owner == SpecialMoveController.ActiveSide.P1)
                {
                    if (FieldCaster.instance != null)
                    {
                        int autoSlot = GetAutoSlotIndexForP1();
                        FieldCaster.instance.ReplaceP1_FieldCard(this.gameObject);
                    }
                    else
                    {
                        Debug.LogWarning("[DeckCardDisplay] FieldCaster.instance ist null, FieldCard konnte nicht gesetzt werden (P1).");
                    }
                }
                else
                {
                    if (FieldCaster_P2.instance != null)
                    {
                        int autoSlot = GetAutoSlotIndexForP2();
                        FieldCaster_P2.instance.ReplaceP2_FieldCard(this.gameObject);
                    }
                    else
                    {
                        Debug.LogWarning("[DeckCardDisplay] FieldCaster_P2.instance ist null, FieldCard konnte nicht gesetzt werden (P2).");
                    }
                }

                yield return null;
                yield break;
            }

            if (isTrapCard)
            {
                if (owner == SpecialMoveController.ActiveSide.P1)
                    FieldCardController.instance.AddNewTrapCard(card.FieldCardData, card);
                else
                    FieldCardController_P2.instance.AddNewTrapCard(card.FieldCardData, card);
            }

            if (card != null)
            {
                if (card.IsSpell && spellCaster)
                {
                    spellCaster.Cast(card, owner, this);
                }
                else if (card.IsFigure && figureCaster)
                {
                    figureCaster.Cast(card, owner);

                    SpecialMove figure_CastSpell = card.Figure_SO_Data.SPECIAL_B;
                    if (figure_CastSpell != null)
                    {
                        SpecialMoveController.current.PlaySummonMove(figure_CastSpell, owner, card.Figure_SO_Data);
                    }

                    FieldCard figure_fieldEffect = card.Figure_SO_Data.Figure_FieldEffect;
                    if (figure_fieldEffect != null)
                    {
                        if (owner == SpecialMoveController.ActiveSide.P1)
                            FieldCardController.instance.AddNewFigureFieldCard(figure_fieldEffect);
                        else
                            FieldCardController_P2.instance.AddNewFigureFieldCard(figure_fieldEffect);
                    }
                }
            }

            yield return null;
        }
        #endregion

        #region Move & ReOrder & Particle & Shake
        private void MoveToGraveyard(string overrideName = null)
        {
            string targetName = string.IsNullOrEmpty(overrideName) ? "P1-Graveyard" : overrideName;
            var graveyardObj = GameObject.Find(targetName);
            if (!graveyardObj)
            {
                Debug.LogWarning($"[DeckCardDisplay] Kein '{targetName}' gefunden – Karte bleibt erhalten.");
                return;
            }
            var previousParent = transform.parent;
            transform.SetParent(graveyardObj.transform, false);
            if (deck) deck.ReflowAfterDeparture(previousParent);
            if (cg) cg.blocksRaycasts = false;
            SetInteractable(false);
        }

        public void ReOrderCards()
        {
            var d = deck ?? PlayerDeck.current ?? GameObject.Find("P1-Deck")?.GetComponent<PlayerDeck>();
            if (d != null)
            {
                d.ReflowNow(true);
            }
#if UNITY_EDITOR
            else
            {
                Debug.LogWarning("[DeckCardDisplay] Kein PlayerDeck gefunden für ReOrderCards().");
            }
#endif
        }

        public void PlayDustAnimationAndShake()
        {
            GameObject pointZero = GameObject.Find("PointZero");

            if (pointZero == null)
            {
                Debug.LogWarning("Kein GameObject mit dem Namen 'PointZero' gefunden.");
                return;
            }

            Vector3 dustplace = pointZero.transform.position;

            ParticleController.Instance?.PlayParticleEffect(
                dustplace,
                6,
                new Vector3(20f, 20f, 20f),
                Quaternion.Euler(-90f, 0f, 0f)
            );

            CameraShake.current?.ShakePresentation(0.13f, 3.5f);
        }
        #endregion

        #region Helpers
        private void SetVisible(GameObject go, bool v) { if (go) go.SetActive(v); }
        private void SafeSet(TextMeshProUGUI t, string v) { if (t) t.text = v; }
        private void SetInteractable(bool v) { if (button) button.interactable = v; }

        #endregion
    }
}
