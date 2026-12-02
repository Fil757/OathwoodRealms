using System;
using UnityEngine;

// The model keeps its authored command bindings. Only the shared HUD receives input.
public class FigureButtons : MonoBehaviour
{
    public static FigureButtons Current { get; private set; }
    public GameObject buttonsRoot;
    internal Display_Figure Figure { get; private set; }
    internal FigureButtonTargeting[] Commands { get; private set; }
    private AudioSource sound;
    private static FigureActionPanel panel;

    private void Awake()
    {
        Figure = GetComponentInParent<Display_Figure>();
        if (buttonsRoot)
        {
            buttonsRoot.SetActive(false);
            Commands = buttonsRoot.GetComponentsInChildren<FigureButtonTargeting>(true);
        }
        sound = transform.Find("Standard_ButtonSound")?.GetComponent<AudioSource>();
    }

    internal bool AcceptsInput(TurnManager turns) =>
        turns && turns.CanUseP1Hand && !turns.IsActionLocked() && Figure &&
        Figure.isActiveAndEnabled && Figure.FIGURE_HEALTH > 0 &&
        !(Figure.TryGetComponent<FigureActionLock>(out var actionLock) && actionLock.IsLocked);

    internal bool HasSelection(TurnManager turns) =>
        turns && turns.activePlayer == "P1" && Figure && Figure.isActiveAndEnabled &&
        Figure.FIGURE_HEALTH > 0 && turns.current_figure_P1 == Figure.gameObject &&
        (!GameOverController.current || !GameOverController.current.HasEnded);

    public void ActivateButtons()
    {
        var turns = TurnManager.current;
        if (!AcceptsInput(turns) || Commands == null) return;
        // A summon can be clicked before the deferred array refresh.
        if (turns.Figures_P1 == null || Array.IndexOf(turns.Figures_P1, Figure.gameObject) < 0)
            turns.RefreshFiguresFromScene();
        int slot = Array.IndexOf(turns.Figures_P1, Figure.gameObject);
        if (slot < 0 || slot > 2) return;

        if (!panel)
        {
            var hud = GameProcessController.instance?.GUI_Canvas_P1;
            var prefab = Resources.Load<FigureActionPanel>("FigureActionPanel");
            if (!hud || !prefab) return;
            panel = Instantiate(prefab, hud.transform, false);
            panel.transform.SetAsFirstSibling(); // modal UI and tutorial slides stay above it
        }

        GuardTokenActionPanel.Close();
        turns.manual_attack_target_P1 = null;
        turns.SetCurrentFigureP1(slot);
        Current = this;
        panel.Show(this);
        TutorialHintManager.current?.Show_EachFigureButton(1f);
    }

    internal void PlayActionSound()
    {
        if (sound) sound.Play();
    }

    internal bool IsEnemy(Display_Figure enemy)
    {
        if (!enemy || !enemy.isActiveAndEnabled || enemy.FIGURE_HEALTH <= 0) return false;
        if (enemy.transform.parent && enemy.transform.parent.name == "P2_Figures") return true;
        if (!PlayerBaseController.current || enemy.gameObject != PlayerBaseController.current.P2_Base_P1_View)
            return false;
        var enemies = TurnManager.current.Figures_P2;
        if (enemies != null)
            foreach (var figure in enemies)
                if (figure && figure.activeInHierarchy && figure.TryGetComponent<Display_Figure>(out var display) &&
                    display.FIGURE_HEALTH > 0) return false;
        return true;
    }

    internal bool AttackEnemy(Display_Figure enemy)
    {
        var turns = TurnManager.current;
        var attacks = AttackController.current;
        if (Current != this || !AcceptsInput(turns) || !IsEnemy(enemy) || !attacks ||
            turns.current_figure_P1 != Figure.gameObject || Figure.IS_ATTACKING)
            return false;
        if (Figure.FIGURE_LOAD < Figure.FIGURE_COST)
        {
            Messagebox.current?.ShowMessageBox("Not enough Mana for this");
            return false;
        }

        turns.manual_attack_target_P1 = enemy.gameObject;
        PlayActionSound();
        turns.LockActions();
        attacks.FigureAttackP1();
        turns.UnlockActionsAfterSeconds(.35f);
        if (panel) panel.HideActions();
        return true;
    }

    public void DeactivateButtons()
    {
        if (Current != this) return;
        Current = null;
        if (panel) panel.gameObject.SetActive(false);
    }

    private void OnDisable() => DeactivateButtons();
}
