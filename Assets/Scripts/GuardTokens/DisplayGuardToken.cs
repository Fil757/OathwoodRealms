using UnityEngine;
using System.Collections.Generic;

public class DisplayGuardToken : MonoBehaviour
{
    internal const int SpendAmount = 20;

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
        isDefending = true;
    }

    internal void Undefend()
    {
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
            if (token.isActiveAndEnabled && !token.isUsed && token.isDefending && token.transform.parent &&
                token.transform.parent.name == tokenContainer)
                guards.Add(token);
        }
        if (guards.Count == 0) return false;

        guards[Random.Range(0, guards.Count)].RemoveFromBoard();
        return true;
    }

    private void RemoveFromBoard()
    {
        isUsed = true;
        isDefending = false;
        gameObject.SetActive(false);
        // Release the field slot immediately, before Unity's deferred destruction.
        transform.SetParent(null);
        var turns = TurnManager.current;
        if (turns)
        {
            if (turns.current_token_P1 == gameObject) turns.current_token_P1 = null;
            if (turns.current_token_P2 == gameObject) turns.current_token_P2 = null;
        }
        Destroy(gameObject);
    }

    internal bool TrySpend(Display_Figure figure, FigureStat stat)
    {
        if (isUsed || !isActiveAndEnabled || !figure || !figure.isActiveAndEnabled ||
            figure.FIGURE_HEALTH <= 0)
            return false;

        switch (stat)
        {
            case FigureStat.LOAD:
                figure.FIGURE_LOAD = Mathf.Clamp(figure.FIGURE_LOAD + SpendAmount, 0, 100);
                break;
            case FigureStat.HEALTH:
                if (figure.FIGURE_MAX_HEALTH <= 0) return false;
                figure.FIGURE_HEALTH = Mathf.Min(figure.FIGURE_HEALTH + SpendAmount, figure.FIGURE_MAX_HEALTH);
                break;
            default:
                return false;
        }

        RemoveFromBoard();
        figure.RefreshUI();

        if (stat == FigureStat.LOAD)
        {
            FieldCardController.instance?.Figure_TakenLoad(figure.gameObject, SpendAmount);
            FieldCardController_P2.instance?.Figure_TakenLoad(figure.gameObject, SpendAmount);
        }
        else
        {
            FieldCardController.instance?.Figure_TakenHealing(figure.gameObject, SpendAmount);
            FieldCardController_P2.instance?.Figure_TakenHealing(figure.gameObject, SpendAmount);
        }
        return true;
    }

    public void AnimateTokenUse()
    {
        // Hier können Sie die Animation für die Verwendung des Tokens implementieren.
        // Zum Beispiel könnten Sie eine Animation abspielen oder das Token visuell entfernen.
        Debug.Log("[DisplayGuardToken] Token verwendet und Animation abgespielt.");
    }

}
