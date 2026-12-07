using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public sealed class GuardTokenActionPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text prompt;
    [SerializeField] private Button spendMana, spendHealth, defend, cancel;

    private static GuardTokenActionPanel panel;
    private TMP_Text selectionName, defendLabel;
    private TurnManager.TokenSpend pending;
    private int openedFrame;

    internal static bool IsChoosingFigure => panel && panel.isActiveAndEnabled &&
        panel.pending != TurnManager.TokenSpend.None;

    private List<GameObject> Selected => TurnManager.current.current_tokens_P1;

    private bool CanAct => TurnManager.current && Selected.Count > 0 && TurnManager.current.CanUseP1Board &&
        !TurnManager.current.IsActionLocked();

    private bool ShouldDefend =>
        Selected.Exists(token => TryGetAvailableToken(token, out var state) && !state.isDefending);

    private static bool TryGetAvailableToken(GameObject token, out DisplayGuardToken state)
    {
        state = null;
        return token && token.activeInHierarchy && token.transform.parent && token.transform.parent.name == "P1_GuardTokens" &&
            token.TryGetComponent(out state) && state.isActiveAndEnabled && !state.isUsed;
    }

    private void Awake()
    {
        selectionName = transform.Find("Figure")?.GetComponent<TMP_Text>();
        defendLabel = defend.transform.Find("Contents/Action")?.GetComponent<TMP_Text>();
        spendMana.onClick.AddListener(() => SelectSpend(TurnManager.TokenSpend.Mana));
        spendHealth.onClick.AddListener(() => SelectSpend(TurnManager.TokenSpend.Health));
        cancel.onClick.AddListener(Close);
        defend.onClick.AddListener(ChangeDefense);
    }

    internal static void Open(GameObject token, bool selectAll)
    {
        var turns = TurnManager.current;
        if (!turns || !turns.CanUseP1Board || turns.IsActionLocked() ||
            !TryGetAvailableToken(token, out var clickedToken)) return;
        if (!panel)
        {
            var hud = GameProcessController.instance?.GUI_Canvas_P1;
            var prefab = Resources.Load<GuardTokenActionPanel>("GuardTokenActionPanel");
            if (!hud || !prefab) return;
            panel = Instantiate(prefab, hud.transform, false);
            panel.transform.SetAsFirstSibling();
        }

        FigureButtons.Current?.DeactivateButtons();
        if (selectAll)
        {
            panel.ClearSelection();
            foreach (Transform sibling in token.transform.parent)
            {
                if (TryGetAvailableToken(sibling.gameObject, out var state) && state.isDefending == clickedToken.isDefending)
                    panel.SelectToken(sibling.gameObject);
            }
        }
        else if (panel.Selected.Remove(token))
        {
            token.GetComponent<FigureGroundMark>()?.ClearSelection();
        }
        else
        {
            panel.SelectToken(token);
        }
        turns.current_token_P1 = panel.Selected.Count > 0 ? panel.Selected[panel.Selected.Count - 1] : null;
        if (panel.Selected.Count == 0)
        {
            Close();
            return;
        }
        panel.openedFrame = Time.frameCount;
        panel.gameObject.SetActive(true);
        panel.RefreshView();
    }

    private void SelectToken(GameObject token)
    {
        Selected.Add(token);
        FigureGroundMark.ForToken(token.transform)?.Show(false, false);
    }

    private void SelectSpend(TurnManager.TokenSpend spend)
    {
        if (!CanAct) return;
        pending = spend;
        RefreshView();
    }

    private void RefreshView()
    {
        int count = Selected.Count;
        if (selectionName) selectionName.text = count == 1 ? "Guard token" : $"{count} Guard tokens";
        bool choosing = pending != TurnManager.TokenSpend.None;
        int amount = count * DisplayGuardToken.SpendAmount;
        prompt.text = choosing ? "Choose your figure" : $"+{amount} mana / +{amount} HP";
        if (defendLabel) defendLabel.text = ShouldDefend ? "Defend" : "Undefend";
        spendMana.interactable = pending != TurnManager.TokenSpend.Mana;
        spendHealth.interactable = pending != TurnManager.TokenSpend.Health;
        defend.interactable = true;
        defend.gameObject.SetActive(!choosing);
        cancel.gameObject.SetActive(choosing);
    }

    private void ChangeDefense()
    {
        if (!CanAct || pending != TurnManager.TokenSpend.None) return;
        bool shouldDefend = ShouldDefend;
        var tokens = Selected.ToArray();
        Close();
        foreach (var token in tokens)
        {
            if (!TryGetAvailableToken(token, out var state)) continue;
            if (shouldDefend) state.Defend();
            else state.Undefend();
        }
    }

    internal static bool ChooseFigure(Display_Figure figure)
    {
        if (!IsChoosingFigure || !panel.CanAct || !figure || !figure.isActiveAndEnabled ||
            figure.FIGURE_HEALTH <= 0 || !figure.transform.parent || figure.transform.parent.name != "P1_Figures")
            return false;

        var turns = TurnManager.current;
        var tokens = panel.Selected.ToArray();
        var stat = panel.pending == TurnManager.TokenSpend.Mana
            ? DisplayGuardToken.FigureStat.LOAD : DisplayGuardToken.FigureStat.HEALTH;
        var spend = panel.pending;
        Close();
        bool applied = false;
        foreach (var token in tokens)
        {
            if (TryGetAvailableToken(token, out var state))
                applied |= state.TrySpend(figure, stat);
        }
        if (!applied) return false;

        turns.chosen_by_token_figure_P1 = figure.gameObject;
        turns.chosen_token_spend_P1 = spend;
        return true;
    }

    internal static void Close()
    {
        if (panel) panel.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (TCG.CharacterCutInPlayer.BlocksInput) return;
        var rect = (RectTransform)transform;
        FigureActionPanel.FitToHud(rect);
        if (!TurnManager.current)
        {
            Close();
            return;
        }
        bool changed = false;
        for (int i = Selected.Count - 1; i >= 0; i--)
        {
            if (TryGetAvailableToken(Selected[i], out _)) continue;
            if (Selected[i]) Selected[i].GetComponent<FigureGroundMark>()?.ClearSelection();
            Selected.RemoveAt(i);
            changed = true;
        }
        if (!CanAct || Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            return;
        }
        if (changed) RefreshView();
        if (Time.frameCount != openedFrame && Input.GetMouseButtonDown(0) &&
            !RectTransformUtility.RectangleContainsScreenPoint(rect, Input.mousePosition))
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = Input.mousePosition }, hits);
            var token = hits.Count > 0 ? hits[0].gameObject.GetComponentInParent<DisplayGuardToken>() : null;
            var figure = hits.Count > 0 ? hits[0].gameObject.GetComponentInParent<Display_Figure>() : null;
            bool choosingOwnFigure = IsChoosingFigure && figure && figure.isActiveAndEnabled &&
                figure.FIGURE_HEALTH > 0 && figure.transform.parent && figure.transform.parent.name == "P1_Figures";
            if ((!token || !TryGetAvailableToken(token.gameObject, out _)) && !choosingOwnFigure) Close();
            return;
        }
        if (Input.GetKeyDown(KeyCode.M)) SelectSpend(TurnManager.TokenSpend.Mana);
        else if (Input.GetKeyDown(KeyCode.H)) SelectSpend(TurnManager.TokenSpend.Health);
        else if (Input.GetKeyDown(KeyCode.D)) ChangeDefense();
    }

    private void ClearSelection()
    {
        foreach (var token in Selected)
            if (token) token.GetComponent<FigureGroundMark>()?.ClearSelection();
        Selected.Clear();
    }

    private void OnDisable()
    {
        if (TurnManager.current) ClearSelection();
        pending = TurnManager.TokenSpend.None;
    }
}
