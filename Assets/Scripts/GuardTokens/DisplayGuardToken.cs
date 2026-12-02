using UnityEngine;
using System.Collections.Generic;

public class DisplayGuardToken : MonoBehaviour
{
    public bool isUsed = false;
    public bool isDefending;

    public enum FigureStat
    {
        LOAD,
        HEALTH
    }

    public void Defend()
    {
        if (isUsed || !isActiveAndEnabled) return;
        isUsed = true;
        isDefending = true;
    }

    internal void ResetForTurn()
    {
        isUsed = false;
        isDefending = false;
    }

    internal static bool TryBlockAttack(GameObject defendedFigure)
    {
        if (!defendedFigure || !defendedFigure.transform.parent) return false;
        string owner = defendedFigure.transform.parent.name;
        if (owner != "P1_Figures" && owner != "P2_Figures") return false;

        string tokenContainer = owner == "P1_Figures" ? "P1_GuardTokens" : "P2_GuardTokens";
        var guards = new List<DisplayGuardToken>();
        foreach (var token in FindObjectsByType<DisplayGuardToken>(FindObjectsSortMode.None))
        {
            if (token.isActiveAndEnabled && token.isDefending && token.transform.parent &&
                token.transform.parent.name == tokenContainer)
                guards.Add(token);
        }
        if (guards.Count == 0) return false;

        var guard = guards[Random.Range(0, guards.Count)];
        guard.isDefending = false;
        guard.gameObject.SetActive(false);
        // Release the field slot immediately, before Unity's deferred destruction.
        guard.transform.SetParent(null);
        var turns = TurnManager.current;
        if (turns)
        {
            if (turns.current_token_P1 == guard.gameObject) turns.current_token_P1 = null;
            if (turns.current_token_P2 == guard.gameObject) turns.current_token_P2 = null;
        }
        Destroy(guard.gameObject);
        return true;
    }

    public void GiveStatToMainFigure(GameObject mainFigure, int amount, FigureStat stat)
    {
        if (isUsed || amount <= 0) return;

        if (!mainFigure)
        {
            Debug.LogWarning("[DisplayGuardToken] mainFigure == null.");
            return;
        }

        var display = mainFigure.GetComponent<Display_Figure>();

        if (!display)
        {
            Debug.LogWarning($"[DisplayGuardToken] Display_Figure fehlt auf '{mainFigure.name}'.");
            return;
        }

        if (!display.isActiveAndEnabled || display.FIGURE_HEALTH <= 0) return;

        switch (stat)
        {
            case FigureStat.LOAD:
                display.FIGURE_LOAD = Mathf.Clamp(display.FIGURE_LOAD + amount, 0, 100);
                break;

            case FigureStat.HEALTH:
                if (display.FIGURE_MAX_HEALTH <= 0) return;
                display.FIGURE_HEALTH = Mathf.Min(display.FIGURE_HEALTH + amount, display.FIGURE_MAX_HEALTH);
                break;

            default:
                return;
        }

        isUsed = true;
        display.RefreshUI();

        if (stat == FigureStat.LOAD)
        {
            FieldCardController.instance?.Figure_TakenLoad(mainFigure, amount);
            FieldCardController_P2.instance?.Figure_TakenLoad(mainFigure, amount);
        }
        else
        {
            FieldCardController.instance?.Figure_TakenHealing(mainFigure, amount);
            FieldCardController_P2.instance?.Figure_TakenHealing(mainFigure, amount);
        }
    }

    public void AnimateTokenUse()
    {
        // Hier können Sie die Animation für die Verwendung des Tokens implementieren.
        // Zum Beispiel könnten Sie eine Animation abspielen oder das Token visuell entfernen.
        Debug.Log("[DisplayGuardToken] Token verwendet und Animation abgespielt.");
    }

}
