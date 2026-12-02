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
    private TMP_Text selectionName;
    private TurnManager.TokenSpend pending;
    private int openedFrame;

    internal static bool IsChoosingFigure => panel && panel.isActiveAndEnabled &&
        panel.pending != TurnManager.TokenSpend.None;

    private List<GameObject> Selected => TurnManager.current.current_tokens_P1;

    private bool CanAct => TurnManager.current && Selected.Count > 0 && TurnManager.current.CanUseP1Board &&
        !TurnManager.current.IsActionLocked();

    private static bool IsAvailable(GameObject token) =>
        token && token.activeInHierarchy && token.transform.parent && token.transform.parent.name == "P1_GuardTokens" &&
        token.TryGetComponent<DisplayGuardToken>(out var state) && state.isActiveAndEnabled && !state.isUsed;

    private void Awake()
    {
        selectionName = transform.Find("Figure")?.GetComponent<TMP_Text>();
        spendMana.onClick.AddListener(() => SelectSpend(TurnManager.TokenSpend.Mana));
        spendHealth.onClick.AddListener(() => SelectSpend(TurnManager.TokenSpend.Health));
        cancel.onClick.AddListener(Close);
        defend.onClick.AddListener(Defend);
    }

    internal static void Open(GameObject token)
    {
        var turns = TurnManager.current;
        if (!turns || !turns.CanUseP1Board || turns.IsActionLocked() || !IsAvailable(token)) return;
        if (!panel)
        {
            var hud = GameProcessController.instance?.GUI_Canvas_P1;
            var prefab = Resources.Load<GuardTokenActionPanel>("GuardTokenActionPanel");
            if (!hud || !prefab) return;
            panel = Instantiate(prefab, hud.transform, false);
            panel.transform.SetAsFirstSibling();
        }

        FigureButtons.Current?.DeactivateButtons();
        if (panel.Selected.Remove(token))
        {
            token.GetComponent<FigureGroundMark>()?.ClearSelection();
        }
        else
        {
            panel.Selected.Add(token);
            FigureGroundMark.ForToken(token.transform)?.Show(false, false);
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
        prompt.text = choosing ? "Choose your figure" : $"+{count * 10} mana / +{count * 15} HP";
        spendMana.interactable = pending != TurnManager.TokenSpend.Mana;
        spendHealth.interactable = pending != TurnManager.TokenSpend.Health;
        defend.interactable = true;
        defend.gameObject.SetActive(!choosing);
        cancel.gameObject.SetActive(choosing);
    }

    private void Defend()
    {
        if (!CanAct) return;
        var tokens = Selected.ToArray();
        Close();
        foreach (var token in tokens)
            if (IsAvailable(token)) token.GetComponent<DisplayGuardToken>().Defend();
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
        int amount = panel.pending == TurnManager.TokenSpend.Mana ? 10 : 15;
        var spend = panel.pending;
        Close();
        bool applied = false;
        foreach (var token in tokens)
        {
            if (!IsAvailable(token)) continue;
            var state = token.GetComponent<DisplayGuardToken>();
            state.GiveStatToMainFigure(figure.gameObject, amount, stat);
            applied |= state.isUsed;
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
            if (IsAvailable(Selected[i])) continue;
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
            if ((!token || !IsAvailable(token.gameObject)) && !choosingOwnFigure) Close();
            return;
        }
        if (Input.GetKeyDown(KeyCode.M)) SelectSpend(TurnManager.TokenSpend.Mana);
        else if (Input.GetKeyDown(KeyCode.H)) SelectSpend(TurnManager.TokenSpend.Health);
        else if (Input.GetKeyDown(KeyCode.D) && pending == TurnManager.TokenSpend.None) Defend();
    }

    private void OnDisable()
    {
        if (TurnManager.current)
        {
            foreach (var token in Selected)
                if (token) token.GetComponent<FigureGroundMark>()?.ClearSelection();
            Selected.Clear();
        }
        pending = TurnManager.TokenSpend.None;
    }
}
