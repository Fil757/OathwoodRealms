using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ArcaneSiegeController : MonoBehaviour
{
    public static ArcaneSiegeController Current { get; private set; }
    public static bool IsBusy => Current && Current.rules.Busy;
    public ArcaneSiegeConfig config;
    public ArcaneSiegeState P1State => states[0];
    public ArcaneSiegeState P2State => states[1];
    public ArcaneSiegeShot CurrentShot => rules.Shot;
    public event Action<ArcaneSiegeShot> ShotStarted, ShotImpacted, ShotFinished;
    public event Action<int, ArcaneSiegeState> StateChanged;
    readonly ArcaneSiegeRules rules = new ArcaneSiegeRules();
    readonly ArcaneSiegeState[] states = new ArcaneSiegeState[2];
    readonly bool[] announced = new bool[2];
    readonly Transform[] fields = new Transform[2];
    PlayerBaseController bases;
    TurnManager turns;
    Transform ongoing;
    TCG.FigureCaster[] casters;
    ArcaneSiegePresentation view;
    float elapsed;
    bool fired, hit;
    int observedSide = -1;

    public void Initialize(PlayerBaseController owner, ArcaneSiegeConfig settings)
    {
        bases = owner;
        config = settings;
        turns = TurnManager.current;
        if (!config || !turns) { enabled = false; Debug.LogError("Arcane Siege requires config and TurnManager.", this); return; }
        Current = this;
        fields[0] = GameObject.Find("Game-Canvas/P1_Figures")?.transform;
        fields[1] = GameObject.Find("Game-Canvas/P2_Figures")?.transform;
        ongoing = GameObject.Find("OngoingSpecialMoves")?.transform;
        casters = FindObjectsByType<TCG.FigureCaster>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        view = ArcaneSiegePresentation.Create(this, bases);
        Bind(bases.P1_Base_P1_View, 0); Bind(bases.P1_Base_P2_View, 0);
        Bind(bases.P2_Base_P1_View, 1); Bind(bases.P2_Base_P2_View, 1);
        RefreshAvailability();
    }

    void Bind(GameObject root, int side)
    {
        if (!root) return;
        // The portrait frame receives HUD raycasts; it is not necessarily the stats root.
        var station = root.GetComponentInChildren<BaseStationFrame>(true);
        if (station) station.raycastTarget = true;
        GameObject target = station ? station.gameObject : root;
        var input = target.GetComponent<ArcaneSiegeInput>() ?? target.AddComponent<ArcaneSiegeInput>();
        input.Initialize(this, side);
    }

    public int UsedThisTurn(int side) => rules.Used(side);
    public ArcaneSiegeState State(int side) => states[side];
    public int Mana(int side) => Stats(side) ? Stats(side).FIGURE_LOAD : 0;
    Display_Figure Stats(int side)
    {
        var root = side == 0 ? bases.P1_Base_P1_View : bases.P2_Base_P2_View;
        return root ? root.GetComponent<Display_Figure>() : null;
    }
    bool Ended => !bases || !Stats(0) || !Stats(1) || Stats(0).FIGURE_HEALTH <= 0 ||
        Stats(1).FIGURE_HEALTH <= 0 || (GameOverController.current && GameOverController.current.HasEnded);

    public bool HasLivingEnemy(int side)
    {
        var field = fields[1 - side];
        if (!field) return true; // missing references must never unlock an attack
        for (int i = 0; i < field.childCount; i++)
        {
            var child = field.GetChild(i);
            if (child.gameObject.activeInHierarchy && child.TryGetComponent<Display_Figure>(out var df) && df.FIGURE_HEALTH > 0)
                return true;
        }
        return false;
    }

    bool OtherActionRunning()
    {
        if (!turns || turns.IsActionLocked() || GuardTokenActionPanel.IsChoosingFigure ||
            (ongoing && ongoing.childCount > 0) || TCG.DeckCardDisplay.HasGameplayFlight ||
            (AttackController.current && AttackController.current.HasActiveAttacks) ||
            (DamageToFigure.current && DamageToFigure.current.HasPendingDeaths) ||
            (TargetingSystem.current && TargetingSystem.current.HasPendingTargeting)) return true;
        if (casters != null)
            foreach (var caster in casters) if (caster && caster.HasPendingSummons) return true;
        for (int side = 0; side < 2; side++)
        {
            if (!fields[side]) return true;
            for (int i = 0; i < fields[side].childCount; i++)
            {
                var child = fields[side].GetChild(i);
                if (!child.gameObject.activeInHierarchy) continue;
                if (child.TryGetComponent<Display_Figure>(out var df) && df.IS_ATTACKING) return true;
                if (child.TryGetComponent<FigureActionLock>(out var action) && action.IsLocked) return true;
            }
        }
        return false;
    }

    public bool CanFire(int side)
    {
        if (!isActiveAndEnabled || !bases || !turns || !config || side < 0 || side > 1) return false;
        ObserveTurn();
        return rules.CanFire(side, Mana(side), config.minimumMana, config.maximumAttacksPerTurn,
            HasLivingEnemy(side), OtherActionRunning() || (side == 0 && !turns.CanUseP1Hand), Ended);
    }

    public bool TryFire(int side)
    {
        if (!CanFire(side)) return false;
        if (!rules.TryFire(side, Mana(side), config.minimumMana, config.maximumAttacksPerTurn,
            config.damageMultiplier, HasLivingEnemy(side), OtherActionRunning(), Ended, out var shot)) return false;
        // Both the usage reservation and lock exist before mana/UI callbacks or another click.
        elapsed = 0; fired = hit = false;
        try
        {
            bases.ConsumeSiegeMana(side, shot.mana);
            FigureButtons.Current?.DeactivateButtons();
            GuardTokenActionPanel.Close();
            SetState(side, ArcaneSiegeState.Charging);
            SetState(1 - side, ArcaneSiegeState.Unavailable);
            view.Begin(shot);
            ShotStarted?.Invoke(shot);
        }
        catch (Exception error) { Debug.LogException(error, this); Abort(); return false; }
        return true;
    }

    void ObserveTurn()
    {
        int side = turns.activePlayer == "P1" ? 0 : turns.activePlayer == "P2" ? 1 : -1;
        if (side == observedSide || side < 0) return;
        if (rules.Busy) Abort();
        observedSide = side;
        rules.BeginTurn(side);
        announced[side] = false;
    }

    public void RefreshAvailability()
    {
        if (!bases || !turns || !config) return;
        ObserveTurn();
        if (rules.Busy) return;
        bool blocked = OtherActionRunning(), ended = Ended;
        for (int side = 0; side < 2; side++)
        {
            bool enemy = HasLivingEnemy(side);
            // Transient locks don't replay the banner. A new defensive creature or mana depletion does.
            if (enemy || Mana(side) < Mathf.Max(1, config.minimumMana)) announced[side] = false;
            bool ready = rules.CanFire(side, Mana(side), config.minimumMana, config.maximumAttacksPerTurn,
                enemy, blocked || (side == 0 && !turns.CanUseP1Hand), ended);
            SetState(side, ready ? ArcaneSiegeState.SiegeReady :
                rules.Used(side) >= Mathf.Max(1, config.maximumAttacksPerTurn) ? ArcaneSiegeState.Exhausted : ArcaneSiegeState.Unavailable);
            if (ready && !announced[side] && view && view.CanAnnounce)
            {
                announced[side] = true;
                view.Announce(side);
            }
        }
    }

    void Update()
    {
        if (!bases || !view || !turns) { if (rules.Busy) Abort(); return; }
        ObserveTurn();
        if (!rules.Busy) { RefreshAvailability(); return; }
        if (GameOverController.current && GameOverController.current.HasEnded) { Abort(); return; }
        try
        {
            elapsed += Time.deltaTime;
            var shot = rules.Shot;
            if (!fired && elapsed >= config.FireTime)
            {
                fired = true; SetState(shot.player, ArcaneSiegeState.Firing); view.Discharge();
            }
            if (!hit && elapsed >= config.ImpactTime && rules.TryImpact(shot.sequence, out shot))
            {
                hit = true; SetState(shot.player, ArcaneSiegeState.Impact);
                bases.ApplySiegeDamage(1 - shot.player, shot.damage);
                view.Impact(); ShotImpacted?.Invoke(shot);
            }
            view.SetTime(elapsed);
            if (elapsed >= config.TotalTime) Finish();
        }
        catch (Exception error) { Debug.LogException(error, this); Abort(); }
    }

    void SetState(int side, ArcaneSiegeState state)
    {
        if (states[side] == state) return;
        states[side] = state;
        StateChanged?.Invoke(side, state);
    }

    void Finish()
    {
        var shot = rules.Shot;
        rules.Finish();
        if (view) view.End();
        SetState(shot.player, ArcaneSiegeState.Exhausted);
        CheckLethal();
        ShotFinished?.Invoke(shot);
    }

    public void Abort()
    {
        if (!rules.Busy) return;
        rules.Finish(); // mana and usage stay committed; no delayed damage survives interruption
        if (view) view.End();
        states[rules.Shot.player] = ArcaneSiegeState.Exhausted;
        CheckLethal();
    }

    void CheckLethal()
    {
        if (!bases || !GameOverController.current || GameOverController.current.HasEnded) return;
        if (Stats(0) && Stats(0).FIGURE_HEALTH <= 0) GameOverController.current.TriggerGameOver("P1");
        else if (Stats(1) && Stats(1).FIGURE_HEALTH <= 0) GameOverController.current.TriggerGameOver("P2");
    }
    public void SetHover(int side, bool value) { if (view) view.SetHover(side, value); }
    void OnDisable() { Abort(); if (view) view.gameObject.SetActive(false); }
    void OnEnable() { if (view) view.gameObject.SetActive(true); }
    void OnDestroy() { if (view) Destroy(view.gameObject); if (Current == this) Current = null; }
}
