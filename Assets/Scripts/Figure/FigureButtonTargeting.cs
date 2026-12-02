using UnityEngine;
using UnityEngine.UI;

public class FigureButtonTargeting : MonoBehaviour
{
    public Button button;
    public bool isTargetingButton;
    public bool isAttackButton;
    public bool isDefendButton;
    public bool isSpecialButton;
    public float fallbackLockSeconds = 0.35f;

    internal KeyCode Shortcut => isTargetingButton ? KeyCode.T : isAttackButton ? KeyCode.A :
        isDefendButton ? KeyCode.D : isSpecialButton ? KeyCode.S : KeyCode.None;

    internal void Execute(FigureButtons owner)
    {
        var turns = TurnManager.current;
        if (!owner || FigureButtons.Current != owner || !owner.AcceptsInput(turns) ||
            turns.current_figure_P1 != owner.Figure.gameObject) return;

        owner.PlayActionSound();
        if (isTargetingButton)
        {
            // Keep the panel open across the roll and delayed target assignment.
            TargetingSystem.current?.RunAutoTargetingForCurrentP1();
            return;
        }

        if (isSpecialButton && SpecialMoveController.current)
            SpecialMoveController.current.Play_SpecialMove_currentFigure_A();
        else if ((isAttackButton || isDefendButton) && AttackController.current)
        {
            turns.LockActions();
            if (isAttackButton) AttackController.current.FigureAttackP1();
            else AttackController.current.Activate_Defense_Current_Figure_P1();
            turns.UnlockActionsAfterSeconds(fallbackLockSeconds);
        }
        else return;

        turns.ClearCurrentSelectionForActiveSide();
        owner.DeactivateButtons();
    }
}
