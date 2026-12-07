using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public sealed class FigureActionPanel : MonoBehaviour
{
    [System.Serializable]
    public sealed class ActionRow
    {
        public Button button;
        public KeyCode shortcut;
        public TMP_Text cost;
        public CanvasGroup contents;
        [System.NonSerialized] public FigureButtonTargeting command;
    }

    public TMP_Text figureName, mana, targetName;
    public Image portrait;
    public ActionRow[] rows;

    private FigureButtons owner;
    private Display_Figure markedTarget;
    private FigureGroundMark selectionMark, targetMark;
    private RectTransform panel;
    private CanvasGroup visibility;

    private void Awake()
    {
        panel = (RectTransform)transform;
        visibility = gameObject.AddComponent<CanvasGroup>();
        foreach (var row in rows)
        {
            row.button.onClick.AddListener(() => Use(row));
            if (row.shortcut == KeyCode.A) row.button.gameObject.SetActive(false);
            if (row.shortcut == KeyCode.D || row.shortcut == KeyCode.S)
                ((RectTransform)row.button.transform).anchoredPosition += Vector2.up * 50f;
        }
        panel.sizeDelta -= new Vector2(0f, 50f);
        if (panel.Find("Carved back") is RectTransform back) back.sizeDelta -= new Vector2(0f, 50f);
    }

    internal void Show(FigureButtons next)
    {
        ClearMarks();
        owner = next;
        gameObject.SetActive(true);
        visibility.alpha = 1f;
        visibility.blocksRaycasts = true;
        visibility.interactable = true;
        var figure = owner.Figure;
        figureName.text = figure.FIGURE_NAME;
        portrait.sprite = figure.FigurePortraitSprite;
        portrait.enabled = portrait.sprite;
        foreach (var row in rows)
        {
            row.command = null;
            foreach (var command in owner.Commands)
                if (command.Shortcut == row.shortcut) { row.command = command; break; }
        }
        selectionMark = FigureGroundMark.For(figure);
        RefreshView();
    }

    private void Update()
    {
        if (TCG.CharacterCutInPlayer.BlocksInput) return;
        if (!owner || !owner.HasSelection(TurnManager.current))
        {
            if (owner) owner.DeactivateButtons();
            else gameObject.SetActive(false);
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            owner.DeactivateButtons();
            return;
        }
        if (Input.GetMouseButtonDown(0) &&
            (!visibility.blocksRaycasts || !RectTransformUtility.RectangleContainsScreenPoint(panel, Input.mousePosition)))
        {
            // Keep the attacker selected between pressing and releasing over an enemy.
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = Input.mousePosition }, hits);
            var enemy = hits.Count > 0 ? hits[0].gameObject.GetComponentInParent<Display_Figure>() : null;
            if (!enemy && hits.Count > 0)
                enemy = hits[0].gameObject.GetComponentInParent<BaseAttackClick>()?.Figure;
            if (!owner.IsEnemy(enemy)) owner.DeactivateButtons();
            return;
        }
        if (!visibility.interactable || !owner.AcceptsInput(TurnManager.current)) return;
        foreach (var row in rows)
            if (Input.GetKeyDown(row.shortcut)) { Use(row); break; }
    }

    private void LateUpdate() => RefreshView();

    private void RefreshView()
    {
        if (!owner) return;
        var figure = owner.Figure;
        bool hasEnemy = false, threatened = false;
        Display_Figure target = null;
        var enemies = TurnManager.current.Figures_P2;
        if (enemies != null)
        {
            foreach (var go in enemies)
            {
                if (!go || !go.activeInHierarchy || !go.TryGetComponent<Display_Figure>(out var enemy) ||
                    enemy.FIGURE_HEALTH <= 0) continue;
                hasEnemy = true;
                if (go == figure.FIGURE_TARGET) target = enemy;
                if (enemy.FIGURE_TARGET == figure.gameObject) threatened = true;
            }
        }

        if (markedTarget != target)
        {
            if (targetMark) targetMark.ClearSelection();
            markedTarget = target;
            targetMark = target ? FigureGroundMark.For(target) : null;
            if (targetMark) targetMark.Show(true, false);
        }
        if (selectionMark) selectionMark.Show(false, threatened);

        targetName.text = target ? target.FIGURE_NAME : hasEnemy ? "Click an enemy" : "Click enemy base";
        mana.SetText("{0} mana", figure.FIGURE_LOAD);
        foreach (var row in rows)
        {
            bool special = row.shortcut == KeyCode.S;
            int price = special && figure.SPECIAL_A ? figure.SPECIAL_A.SPECIALMOVE_LOAD_COST : figure.FIGURE_COST;
            if (special && !figure.SPECIAL_A) row.cost.text = "—";
            else row.cost.SetText("{0}", price);
            bool available = owner.AcceptsInput(TurnManager.current) && row.shortcut != KeyCode.A &&
                row.command && figure.FIGURE_LOAD >= price &&
                (!special || figure.SPECIAL_A) && (row.shortcut != KeyCode.A || target || !hasEnemy);
            row.button.interactable = available;
            row.contents.alpha = available ? 1f : .57f;
        }

        FitToHud(panel);
    }

    // Preserve the playable centre and the lower-left base at different Game View sizes.
    internal static void FitToHud(RectTransform panel)
    {
        var viewport = ((RectTransform)panel.parent).rect;
        float scale = Mathf.Min(viewport.width * .19f / panel.rect.width, viewport.height * .46f / panel.rect.height);
        panel.localScale = Vector3.one * Mathf.Min(1.35f, scale);
        panel.anchoredPosition = new Vector2(9f, viewport.height * .025f);
    }

    private void Use(ActionRow row)
    {
        if (!owner || !visibility.interactable || row.shortcut == KeyCode.A) return;
        RefreshView(); // validate against this frame's mana and target even on rapid repeated input
        if (row.button.interactable && row.command) row.command.Execute(owner);
    }

    internal void HideActions()
    {
        visibility.alpha = 0f;
        visibility.blocksRaycasts = false;
        visibility.interactable = false;
    }

    private void ClearMarks()
    {
        if (selectionMark) selectionMark.ClearSelection();
        if (targetMark) targetMark.ClearSelection();
        selectionMark = targetMark = null;
        markedTarget = null;
    }

    private void OnDisable()
    {
        ClearMarks();
        owner = null;
    }
}
