using System;
using System.Collections;
using System.Collections.Generic;
using TCG;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A scene-owned modal. Only the runner that requested a choice consumes its result.
public sealed class FieldTargetSelectionMenu : MonoBehaviour
{
    public static FieldTargetSelectionMenu Instance { get; private set; }
    public bool IsOpen => _onConfirmed != null || _automatic;

    [SerializeField] private GameObject backdrop;
    [SerializeField] private RectTransform panel;
    [SerializeField] private FieldTargetSelectionOption optionTemplate;
    [SerializeField] private TMP_Text prompt;
    [SerializeField] private TMP_Text confirmLabel;
    [SerializeField] private TMP_Text selectionCount;
    [SerializeField] private TMP_Text pageNumber;
    [SerializeField] private Button previousPage, nextPage, confirm;
    [SerializeField] private Transform cardLibrary;

    private const int PageSize = 3;
    private readonly FieldTargetSelectionOption[] _options = new FieldTargetSelectionOption[PageSize];
    private readonly List<ICardSelectionTarget> _targets = new();
    private readonly HashSet<ICardSelectionTarget> _selected = new();
    private readonly List<Button> _navigation = new();
    private readonly Dictionary<DeckCard, DeckCardDisplay> _templates = new();
    private readonly Dictionary<FieldCard, DeckCardDisplay> _fieldTemplates = new();
    private DeckCardDisplay _spellTemplate;
    private SpellSelectionPreview _spellPreview;
    private Action _onConfirmed, _onClosed;
    private bool _automatic;
    private MonoBehaviour _requester;
    private GameObject _previousFocus;
    private int _requestedCount, _page;
    private bool _allowSkip;
    private int Required => Mathf.Min(_requestedCount, _targets.Count);
    private int PageCount => Mathf.CeilToInt((float)_targets.Count / PageSize);

    private void Awake()
    {
        backdrop.SetActive(false);
        foreach (var template in cardLibrary.GetComponentsInChildren<DeckCardDisplay>(true))
        {
            if (!template.card) continue;
            _templates.TryAdd(template.card, template);
            if (!_spellTemplate && template.card.IsSpell) _spellTemplate = template;
            if (template.card.FieldCardData) _fieldTemplates.TryAdd(template.card.FieldCardData, template);
        }
        for (int i = 0; i < PageSize; i++)
        {
            var option = i == 0 ? optionTemplate : Instantiate(optionTemplate, optionTemplate.transform.parent);
            option.Button.onClick.AddListener(() => Toggle(option.Target));
            _options[i] = option;
        }
        previousPage.onClick.AddListener(() => ShowPage(_page - 1));
        nextPage.onClick.AddListener(() => ShowPage(_page + 1));
        confirm.onClick.AddListener(Confirm);
    }

    private void OnEnable() => Instance = this;

    private void OnDisable()
    {
        Close();
        if (Instance == this) Instance = null;
    }

    public IEnumerator Choose<T>(IReadOnlyList<T> targets, int requiredCount,
        Action<IReadOnlyList<T>> onConfirmed, MonoBehaviour requester, string title = "Choose cards to destroy",
        bool allowSkip = false, DeckCard sourceSpell = null, Action onOpened = null, Action onClosed = null)
        where T : class, ICardSelectionTarget
    {
        while (IsOpen && requester && requester.isActiveAndEnabled) yield return null;
        if (!this || !isActiveAndEnabled || !requester || !requester.isActiveAndEnabled ||
            requiredCount <= 0 || onConfirmed == null)
            yield break;

        foreach (var target in targets)
            if (target.IsAvailable) _targets.Add(target);
        if (_targets.Count == 0) yield break;

        _onConfirmed = () =>
        {
            var chosen = new List<T>(_selected.Count);
            foreach (var target in targets)
                if (_selected.Contains(target)) chosen.Add(target);
            onConfirmed(chosen);
        };
        _requester = requester;
        _requestedCount = requiredCount;
        _allowSkip = allowSkip;
        if (prompt) prompt.text = title;
        _previousFocus = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        try
        {
            backdrop.SetActive(true);
            ShowPage(0);
            ShowSpell(sourceSpell, panel);
            _onClosed = onClosed;
            onOpened?.Invoke();
            while (IsOpen && _requester == requester) yield return null;
        }
        finally
        {
            if (this && IsOpen && _requester == requester) Close();
        }
    }

    // Present the public spell front on the shared canvas during the bot's choice.
    public IEnumerator ShowAutomaticChoice(DeckCard sourceSpell, Action onOpened, MonoBehaviour requester,
        Action onClosed = null, Action onConfirmed = null)
    {
        while (IsOpen && requester && requester.isActiveAndEnabled) yield return null;
        if (!this || !isActiveAndEnabled || !requester || !requester.isActiveAndEnabled) yield break;
        _automatic = true;
        _requester = requester;
        try
        {
            ShowSpell(sourceSpell, null);
            _onClosed = onClosed;
            onOpened?.Invoke();
            float end = Time.unscaledTime + 0.9f;
            while (_automatic && _requester == requester && requester && requester.isActiveAndEnabled &&
                   Time.unscaledTime < end) yield return null;
            if (_automatic && _requester == requester && requester && requester.isActiveAndEnabled)
                onConfirmed?.Invoke();
        }
        finally
        {
            if (this && _automatic && _requester == requester) Close();
        }
    }

    private void ShowSpell(DeckCard spell, RectTransform choicePanel)
    {
        if (!spell) return;
        if (!_templates.TryGetValue(spell, out var template) || !template) template = _spellTemplate;
        _spellPreview = new SpellSelectionPreview((RectTransform)transform, choicePanel);
        _spellPreview.Show(template, spell);
    }

    private void Update()
    {
        if (!IsOpen) return;
        if (!_requester || !_requester.isActiveAndEnabled)
        {
            Close();
            return;
        }
        _spellPreview?.Update();
        if (_automatic || RefreshInvalidTargets()) return;
        foreach (var option in _options)
            if (option.gameObject.activeSelf) option.RefreshDetails();
    }

    private void LateUpdate()
    {
        if (_onConfirmed == null || _navigation.Count == 0 || !EventSystem.current) return;
        var focused = EventSystem.current.currentSelectedGameObject;
        if (!focused || !focused.transform.IsChildOf(panel))
            EventSystem.current.SetSelectedGameObject(_navigation[0].gameObject);
    }

    private bool RefreshInvalidTargets()
    {
        if (_targets.RemoveAll(target => !target.IsAvailable) == 0) return false;
        _selected.RemoveWhere(target => !target.IsAvailable);
        if (_targets.Count == 0) Close();
        else ShowPage(_page);
        return true;
    }

    private void ShowPage(int page)
    {
        _page = Mathf.Clamp(page, 0, PageCount - 1);
        int first = _page * PageSize;
        int visible = Mathf.Min(PageSize, _targets.Count - first);
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
            Mathf.Max(438, Mathf.Min(PageSize, _targets.Count) * 192 + 32));
        for (int i = 0; i < PageSize; i++)
        {
            var option = _options[i];
            option.gameObject.SetActive(i < visible);
            if (i >= visible) continue;
            var target = _targets[first + i];
            DeckCardDisplay template = null;
            if (target.DeckCard) _templates.TryGetValue(target.DeckCard, out template);
            if (!template && target is FieldDestructionTarget field && field.Card)
                _fieldTemplates.TryGetValue(field.Card, out template);
            option.Bind(target, template, (i - (visible - 1) * 0.5f) * 192);
        }
        pageNumber.gameObject.SetActive(PageCount > 1);
        previousPage.gameObject.SetActive(PageCount > 1);
        nextPage.gameObject.SetActive(PageCount > 1);
        pageNumber.text = $"{_page + 1} / {PageCount}";
        previousPage.interactable = _page > 0;
        nextPage.interactable = _page + 1 < PageCount;
        UpdateSelection();
    }

    private void Toggle(ICardSelectionTarget target)
    {
        if (_onConfirmed == null || RefreshInvalidTargets() || !_targets.Contains(target)) return;
        if (!_selected.Remove(target))
        {
            if (Required == 1) _selected.Clear();
            if (_selected.Count < Required) _selected.Add(target);
        }
        UpdateSelection();
    }

    private void UpdateSelection()
    {
        _navigation.Clear();
        foreach (var option in _options)
        {
            if (!option.gameObject.activeSelf) continue;
            bool chosen = _selected.Contains(option.Target);
            option.Mark(chosen, chosen || Required == 1 || _selected.Count < Required);
            if (option.Button.interactable) _navigation.Add(option.Button);
        }
        selectionCount.text = $"{_selected.Count} / {Required} selected";
        bool skipping = _allowSkip && _selected.Count == 0;
        confirm.interactable = skipping || _selected.Count == Required;
        if (confirmLabel) confirmLabel.text = skipping ? "Skip" : "OK";
        if (previousPage.IsInteractable() && previousPage.gameObject.activeSelf) _navigation.Add(previousPage);
        if (nextPage.IsInteractable() && nextPage.gameObject.activeSelf) _navigation.Add(nextPage);
        if (confirm.interactable) _navigation.Add(confirm);
        // Explicit neighbours prevent keyboard navigation from reaching the board behind the modal.
        var events = EventSystem.current;
        bool hasFocus = false;
        for (int i = 0; i < _navigation.Count; i++)
        {
            Button back = _navigation[(i + _navigation.Count - 1) % _navigation.Count];
            Button ahead = _navigation[(i + 1) % _navigation.Count];
            Button button = _navigation[i];
            button.navigation = new Navigation { mode = Navigation.Mode.Explicit,
                selectOnLeft = back, selectOnUp = back, selectOnRight = ahead, selectOnDown = ahead };
            if (events && events.currentSelectedGameObject == button.gameObject) hasFocus = true;
        }
        if (events && !hasFocus && _navigation.Count > 0) events.SetSelectedGameObject(_navigation[0].gameObject);
    }

    private void Confirm()
    {
        if (!_requester || !_requester.isActiveAndEnabled)
        {
            Close();
            return;
        }
        if (_onConfirmed == null || RefreshInvalidTargets() || !confirm.interactable) return;
        // The runner removes these instances before the next request can enumerate the board.
        try
        {
            _onConfirmed();
        }
        finally
        {
            Close();
        }
    }

    private void Close()
    {
        if (!IsOpen) return;
        bool hadInteractiveMenu = !_automatic;
        var onClosed = _onClosed;
        _onClosed = null;
        _automatic = false;
        _onConfirmed = null;
        _requester = null;
        _selected.Clear();
        _targets.Clear();
        _spellPreview?.Hide();
        _spellPreview = null;
        backdrop.SetActive(false);
        if (hadInteractiveMenu && EventSystem.current)
            EventSystem.current.SetSelectedGameObject(_previousFocus && _previousFocus.activeInHierarchy ? _previousFocus : null);
        _previousFocus = null;
        onClosed?.Invoke();
    }
}
