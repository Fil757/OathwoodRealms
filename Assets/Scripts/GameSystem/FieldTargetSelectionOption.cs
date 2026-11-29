using TCG;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public interface ICardSelectionTarget
{
    DeckCard DeckCard { get; }
    bool IsAvailable { get; }
}

public sealed class FieldTargetSelectionOption : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private Image border, fallbackArtwork;
    [SerializeField] private RectTransform previewArea;
    [SerializeField] private TMP_Text cardName, details;
    [SerializeField] private GameObject selectedMarker;

    public Button Button => button;
    public ICardSelectionTarget Target { get; private set; }
    private RectTransform _preview;
    private int _position, _life;

    public void Bind(ICardSelectionTarget target, DeckCardDisplay template, float x)
    {
        var rect = (RectTransform)transform;
        rect.anchoredPosition = new Vector2(x, rect.anchoredPosition.y);
        if (_preview)
        {
            _preview.gameObject.SetActive(false);
            Destroy(_preview.gameObject);
        }
        Target = target;
        DeckCard card = target.DeckCard ? target.DeckCard : template ? template.card : null;
        var field = (target as FieldDestructionTarget)?.Card;
        string title = card ? card.DisplayNameOverride : null;
        if (string.IsNullOrWhiteSpace(title) && field) title = field.Name;
        cardName.text = !string.IsNullOrWhiteSpace(title) ? title : field ? field.name : card.name;
        _position = -1;
        if (target is FieldDestructionTarget) RefreshDetails();
        else details.text = card.IsField && card.FieldCardData.used_as_trap ? "Trap" :
            card.IsField ? "Artifact" : card.CardType.ToString();

        _preview = EffectCardPreview.Create(template, card, previewArea, false);
        fallbackArtwork.sprite = card && card.ArtworkSprite ? card.ArtworkSprite : field ? field.artwork : null;
        fallbackArtwork.enabled = !_preview && fallbackArtwork.sprite;
        if (!_preview) return;

        Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(previewArea, _preview);
        Vector2 size = previewArea.rect.size;
        float scale = Mathf.Min(size.x / Mathf.Max(1, bounds.size.x), size.y / Mathf.Max(1, bounds.size.y));
        _preview.localScale = Vector3.one * scale;
        _preview.anchoredPosition -= (Vector2)bounds.center * scale;
    }

    public void RefreshDetails()
    {
        if (!(Target is FieldDestructionTarget field)) return;
        int position = field.Position;
        int life = field.LifePoints;
        if (position == _position && life == _life) return;
        _position = position;
        _life = life;
        details.text = $"{(field.IsTrap ? "Trap" : "Artifact")} {position}  ·  {life} life";
    }

    public void Mark(bool selected, bool interactable)
    {
        selectedMarker.SetActive(selected);
        border.color = selected ? new Color(0.94f, 0.72f, 0.34f) : new Color(0.41f, 0.35f, 0.26f);
        button.interactable = interactable;
    }
}
