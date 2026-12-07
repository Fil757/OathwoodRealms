using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class PlayerBaseController : MonoBehaviour
{
    public static PlayerBaseController current;
    private PlayerGlassImpact glassImpact;
    [Header("Arcane Siege")]
    public ArcaneSiegeConfig arcaneSiegeConfig;

    void Start()
    {
        if (!arcaneSiegeConfig) arcaneSiegeConfig = Resources.Load<ArcaneSiegeConfig>("ArcaneSiegeConfig");
        var siege = GetComponent<ArcaneSiegeController>() ?? gameObject.AddComponent<ArcaneSiegeController>();
        siege.Initialize(this, arcaneSiegeConfig);
    }

    internal void ConsumeSiegeMana(int side, int invested)
    {
        var primary = side == 0 ? P1_Base_P1_View : P2_Base_P2_View;
        var mirror = side == 0 ? P1_Base_P2_View : P2_Base_P1_View;
        // Set both views before invoking any presentation callbacks.
        var main = primary.GetComponent<Display_Figure>();
        main.FIGURE_LOAD = 0;
        var second = mirror ? mirror.GetComponent<Display_Figure>() : null;
        if (second) second.FIGURE_LOAD = 0;
        if (side == 0) current_P1_Load = 0; else current_P2_Load = 0;
        if (main.LoadBar) main.LoadBar.fillAmount = 0;
        if (second && second.LoadBar) second.LoadBar.fillAmount = 0;
        main.RefreshUI();
        if (second && second != main) second.RefreshUI();
    }

    // The only gameplay entry for reducing base HP. Called after the siege ledger claims impact.
    internal void ApplySiegeDamage(int side, int damage)
    {
        var primary = side == 0 ? P1_Base_P1_View : P2_Base_P2_View;
        var mirror = side == 0 ? P1_Base_P2_View : P2_Base_P1_View;
        var main = primary.GetComponent<Display_Figure>();
        int previous = main.FIGURE_HEALTH;
        int hp = (int)System.Math.Max(0L, (long)previous - Mathf.Max(0, damage));
        main.FIGURE_HEALTH = hp; // Arcane Siege ignores creature/base defense.
        var second = mirror ? mirror.GetComponent<Display_Figure>() : null;
        if (second) second.FIGURE_HEALTH = hp;
        if (side == 0) current_P1_Health = hp; else current_P2_Health = hp;
        RefreshSiegeHealth(main, previous, hp);
        if (second && second != main) RefreshSiegeHealth(second, previous, hp);
        if (hp < previous) ShowOwnHit(primary, (previous - hp) / (float)Mathf.Max(1, main.FIGURE_MAX_HEALTH));
        FieldCardController.instance?.Player_TakenDamage(side == 0 ? "Self" : "Opponent", previous - hp);
        FieldCardController_P2.instance?.Player_TakenDamage(side == 0 ? "Opponent" : "Self", previous - hp);
    }

    static void RefreshSiegeHealth(Display_Figure df, int previous, int hp)
    {
        if (df.HealthBar && HealthBarController.current)
            HealthBarController.current.ChangeHealthBar(previous - hp, df.HealthBar, previous, df.FIGURE_MAX_HEALTH);
        df.RefreshUI();
    }

    [Header("Current Stats of Playerbases")]
    public int current_P1_Health;
    public int current_P1_Load;

    public int current_P2_Health;
    public int current_P2_Load;

    [Header("Scene Views (beide Perspektiven)")]
    public GameObject P1_Base_P1_View;
    public GameObject P1_Base_P2_View;
    public GameObject P2_Base_P2_View;
    public GameObject P2_Base_P1_View;

    [Header("Ornament und Handkarten (zur Zeit nur P1 View)")]
    public GameObject P1_Base_Ornament;
    public GameObject P1_Base_Hand;
    public GameObject P2_Base_Ornament;
    public GameObject P2_Base_Hand;

    [Header("Effect Anchors im Game-Canvas")]
    [Tooltip("z.B. Game-Canvas/P1_Player_Effect_Position")]
    public Transform p1EffectAnchor;
    [Tooltip("z.B. Game-Canvas/P2_Player_Effect_Position")]
    public Transform p2EffectAnchor;

    #region === FX Config ===
    [Header("Particles")]
    [Tooltip("Index im ParticleController für HEAL (siehe ParticleController.particleEffect).")]
    public int healParticleIndex = 2;
    [Tooltip("Index im ParticleController für LOAD.")]
    public int loadParticleIndex = 0;
    [Tooltip("Index im ParticleController für DAMAGE.")]
    public int damageParticleIndex = 8;

    [Tooltip("Einheitliche Partikel-Skalierung für Bases.")]
    public Vector3 particleScale = new Vector3(5f, 5f, 5f);
    [Tooltip("Partikel-Rotation (UI-Topdown).")]
    public Vector3 particleEuler = new Vector3(-90f, 0f, 0f);

    [Header("Popup Offsets")]
    public Vector3 popupOffsetP1 = new Vector3(0f, 150f, 0f);
    public Vector3 popupOffsetP2 = new Vector3(0f, 150f, 0f);

    [Header("Camera Shake (bei Damage)")]
    public bool shakeOnDamage = true;
    public float shakeDuration = 0.75f;
    public float shakeMagnitude = 5f;
    #endregion

    public GameObject tokenprefab;
    public GameObject tokenparent;

    public const int GuardTokenCost = 20;
    public const int MaxGuardTokens = 6;
    public const int MaxGuardTokenSummonsPerTurn = 2;
    public int TokensSummonedThisTurnP1 { get; private set; }

    public bool CanSummonGuardTokenP1 => CanSummonGuardTokenP1From(tokenprefab, tokenparent);

    #region UNITY
    void Awake()
    {
        current = this;
    }

    //TODO: Will be transformed into no update function later
    public void Update()
    {
        current_P1_Health = Get_Player_Health(P1_Base_P1_View);
        current_P2_Health = Get_Player_Health(P2_Base_P2_View);
        current_P1_Load = Get_Player_Load(P1_Base_P1_View);
        current_P2_Load = Get_Player_Load(P2_Base_P2_View);
    }
    #endregion

    #region === API (öffentliche Kurzaufrufe) ===

    public void SpecialMove_PlayerStatChange(GameObject target, string type, int amount)
    {
        switch (target.name)
        {
            case "P1-Base":
                switch (type)
                {
                    case "Healing": Healing_P1(amount); break;
                    case "Loading": Loading_P1(amount); break;
                    case "Damage":  Damaging_P1(amount); break;
                    case "Damage_quiet":  Damaging_P1_quiet(amount); break;
                }
                break;

            case "P2-Base":
                switch (type)
                {
                    case "Healing": Healing_P2(amount); break;
                    case "Loading": Loading_P2(amount); break;
                    case "Damage":  Damaging_P2(amount); break;
                    case "Damage_quiet":  Damaging_P2_quiet(amount); break;
                }
                break;
        }
    }

    public void Healing_P1(int amount)
    {
        Healing_Player_Base(P1_Base_P1_View, amount, "P1-GUI-Layer");
        Healing_Player_Base(P1_Base_P2_View, amount, "P2-GUI-Layer");

        // API-Call FieldCardController
        FieldCardController.instance.Player_TakenHealing("Self", amount);
        FieldCardController_P2.instance.Player_TakenHealing("Opponent", amount);
    }

    public void Healing_P2(int amount)
    {
        Healing_Player_Base(P2_Base_P2_View, amount, "P2-GUI-Layer");
        Healing_Player_Base(P2_Base_P1_View, amount, "P1-GUI-Layer");

        // API-Call FieldCardController
        FieldCardController.instance.Player_TakenHealing("Opponent", amount);
        FieldCardController_P2.instance.Player_TakenHealing("Self", amount);
    }

    public void Loading_P1(int amount)
    {
        Loading_Player_Base(P1_Base_P1_View, amount, "P1-GUI-Layer");
        Loading_Player_Base(P1_Base_P2_View, amount, "P2-GUI-Layer");

        // API-Call FieldCardController
        FieldCardController.instance.Player_TakenLoading("Self", amount);
        FieldCardController_P2.instance.Player_TakenLoading("Opponent", amount);
    }

    public void Loading_P2(int amount)
    {
        Loading_Player_Base(P2_Base_P2_View, amount, "P2-GUI-Layer");
        Loading_Player_Base(P2_Base_P1_View, amount, "P1-GUI-Layer");

        // API-Call FieldCardController
        FieldCardController.instance.Player_TakenLoading("Opponent", amount);
        FieldCardController_P2.instance.Player_TakenLoading("Self", amount);
    }

    public void Damaging_P1(int amount)
    {
        // Kept for serialized legacy bindings. Only Arcane Siege may damage player bases.
    }
    public void Damaging_P1_quiet(int amount)
    {
        // Kept for serialized legacy bindings. Only Arcane Siege may damage player bases.
    }

    public void Damaging_P2(int amount)
    {
        // Kept for serialized legacy bindings. Only Arcane Siege may damage player bases.
    }
    public void Damaging_P2_quiet(int amount)
    {
        // Kept for serialized legacy bindings. Only Arcane Siege may damage player bases.
    }
    #endregion

    #region === Core: Heal / Load / Damage ===
    public void Healing_Player_Base(GameObject playerBase, int amount, string popUpLayer)
    {
        if (amount <= 0) return;
        var df = playerBase.GetComponent<Display_Figure>();

        // --- Bars & Werte ---
        var healthBar = df.HealthBar;
        FlashHeal(healthBar);

        int maxHp = df.FIGURE_MAX_HEALTH;
        int curHp = df.FIGURE_HEALTH;

        HealthBarController.current.ChangeHealthBar(-amount, healthBar, curHp, maxHp);
        df.FIGURE_HEALTH = Mathf.Min(curHp + amount, maxHp);

        AudioManager.Instance?.PlaySFX2D("Healing");


        // --- FX ---
        PlayParticleAt(playerBase, healParticleIndex);
        CreatePopUp("Healing", amount, playerBase, popUpLayer);
    }

    public void Loading_Player_Base(GameObject playerBase, int amount, string popUpLayer)
    {
        var df = playerBase.GetComponent<Display_Figure>();

        // --- Bars & Werte ---
        var loadBar = df.LoadBar;
        FlashLoad(loadBar);

        int cur = df.FIGURE_LOAD;
        int next = Mathf.Clamp(cur + amount, 0, 100);
        LoadBarController.current.GetLoad(amount, loadBar);
        df.FIGURE_LOAD = next;

        AudioManager.Instance?.PlaySFX2D("Loading");

        // --- FX ---
        PlayParticleAt(playerBase, loadParticleIndex);
        CreatePopUp("Loading", amount, playerBase, popUpLayer);
    }

    private enum DamageFeedback { Audible, Quiet, ViewOnly }

    public void Damaging_Player_Base(GameObject playerBase, int amount, string popUpLayer)
        => DamageView(playerBase, amount, popUpLayer, DamageFeedback.Audible);

    public void Damaging_Player_Base_quiet(GameObject playerBase, int amount, string popUpLayer)
        => DamageView(playerBase, amount, popUpLayer, DamageFeedback.Quiet);

    private void DamageView(GameObject playerBase, int amount, string popUpLayer, DamageFeedback feedback)
    {
        // Kept for serialized legacy bindings. Only Arcane Siege may damage player bases.
    }

    private void ShowOwnHit(GameObject target, float fraction)
    {
        var game = GameProcessController.instance;
        if (!game) return;
        bool reverse = game.UI_Cam_P2 && game.UI_Cam_P2.TryGetComponent<Camera>(out var camera) && camera.isActiveAndEnabled;
        if (target != (reverse ? P2_Base_P2_View : P1_Base_P1_View)) return;
        var hud = reverse ? game.GUI_Canvas_P2 : game.GUI_Canvas_P1;
        if (!hud) return;
        if (!glassImpact)
        {
            var overlay = new GameObject("Player glass impact", typeof(RectTransform), typeof(CanvasRenderer), typeof(PlayerGlassImpact));
            glassImpact = overlay.GetComponent<PlayerGlassImpact>();
            glassImpact.raycastTarget = false;
        }
        var rect = glassImpact.rectTransform;
        if (rect.parent != hud.transform)
        {
            rect.SetParent(hud.transform, false);
            rect.gameObject.layer = hud.layer;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        var station = target.GetComponentInChildren<BaseStationFrame>();
        glassImpact.Play(station ? station.RightSide : reverse, fraction);
    }

    public int Get_Player_Health(GameObject playerBase)
    {
        var df = playerBase.GetComponent<Display_Figure>();
        int playerBase_Health = df.FIGURE_HEALTH;

        return playerBase_Health;
    }

    public int Get_Player_Load(GameObject playerBase)
    {
        var df = playerBase.GetComponent<Display_Figure>();
        int playerBase_Load = df.FIGURE_LOAD;

        return playerBase_Load;
    }
    #endregion

    private void Shake_Base(string player)
    {
        if (player == "P1")
        {
            ObjectShaker.ShakeObject(P1_Base_Ornament, 4f, 0.4f);
            ObjectShaker.ShakeObject(P1_Base_Hand, 4f, 0.4f);
        }
        if (player == "P2")
        {
            ObjectShaker.ShakeObject(P2_Base_Ornament, 4f, 0.4f);
            ObjectShaker.ShakeObject(P2_Base_Hand, 4f, 0.4f);
        }
    }

    #region === Helpers (FX & PopUps) ===
    private void PlayParticleAt(GameObject target, int particleIndex)
    {
        // Entscheide anhand der Base, welche Seite das ist
        Transform anchor = null;

        if (target == P1_Base_P1_View || target == P1_Base_P2_View)
        {
            anchor = p1EffectAnchor;
        }
        else if (target == P2_Base_P2_View || target == P2_Base_P1_View)
        {
            anchor = p2EffectAnchor;
        }

        if (anchor == null)
        {
            Debug.LogWarning("[PlayerBaseController] Kein EffectAnchor für " + target.name + " zugewiesen.");
            return;
        }

        ParticleController.Instance.PlayParticleEffect(
            anchor.position,
            particleIndex,
            particleScale,
            Quaternion.Euler(particleEuler)
        );
    }

    private void CreatePopUp(string type, int value, GameObject root, string layer)
    {
        if (PopUp.current == null)
        {
            Debug.LogWarning("[PlayerBaseController] PopUp.current ist null.");
            return;
        }

        Vector3 offset;

        if (root == P1_Base_P1_View || root == P1_Base_P2_View)
            offset = popupOffsetP1;
        else if (root == P2_Base_P1_View || root == P2_Base_P2_View)
            offset = popupOffsetP2;
        else
            offset = popupOffsetP1; // Fallback

        PopUp.current.CreatePopUp(
            type,
            value,
            root,
            offset,
            Vector3.zero,
            layer,
            false
        );
    }

    private static void FlashHeal(Image healthBar)
    {
        HealToFigure.current.FlashLightGreen(2.5f, healthBar);
    }

    private static void FlashLoad(Image loadBar)
    {
        LoadToFigure.current.FlashLightBlue(2.5f, loadBar);
    }
    #endregion

    #region === guard tokens ===

    public void CreateGuardToken_P1()
    => CreateGuardToken_P1_action(tokenprefab, tokenparent);

    public void CreateGuardToken_P1_action(GameObject figurePrefab, GameObject parentObject)
    {
        if (!CanSummonGuardTokenP1From(figurePrefab, parentObject)) return;

        GameObject figure = Instantiate(figurePrefab, parentObject.transform);
        figure.transform.localPosition = Vector3.zero;
        figure.transform.localRotation = Quaternion.identity;

        // Reserve the summon before resource events can trigger another action.
        TokensSummonedThisTurnP1++;
        LoadPaySystem.current.PayLoad(P1_Base_P1_View, GuardTokenCost);
        P1_Base_P1_View.GetComponent<Display_Figure>().RefreshUI();
        if (P1_Base_P2_View && P1_Base_P2_View != P1_Base_P1_View)
        {
            LoadPaySystem.current.PayLoad(P1_Base_P2_View, GuardTokenCost);
            P1_Base_P2_View.GetComponent<Display_Figure>()?.RefreshUI();
        }
    }

    private bool CanSummonGuardTokenP1From(GameObject prefab, GameObject parent)
    {
        var turns = TurnManager.current;
        if (!turns || !turns.CanUseP1Hand || turns.IsActionLocked() || !LoadPaySystem.current ||
            !prefab || !prefab.GetComponent<DisplayGuardToken>() || !parent || !parent.activeInHierarchy ||
            parent.name != "P1_GuardTokens" || TokensSummonedThisTurnP1 >= MaxGuardTokenSummonsPerTurn ||
            parent.GetComponentsInChildren<DisplayGuardToken>(true).Length >= MaxGuardTokens)
            return false;

        return P1_Base_P1_View && P1_Base_P1_View.TryGetComponent<Display_Figure>(out var payer) &&
            payer.FIGURE_LOAD >= GuardTokenCost;
    }

    internal void ResetGuardTokenSummonsP1() => TokensSummonedThisTurnP1 = 0;

    #endregion
}
