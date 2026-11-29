using TCG;
using Side = SpecialMoveController.ActiveSide;

// A choice refers to one occurrence, even when multiple copies use the same DeckCard asset.
internal sealed class GraveyardRecoveryTarget : ICardSelectionTarget
{
    private readonly PlayerDeck deck;
    private readonly PlayerDeck.GraveyardEntry entry;
    private readonly GraveyardAction action;
    private readonly FigureCaster caster;
    private readonly Side recipient;

    internal GraveyardRecoveryTarget(PlayerDeck deck, PlayerDeck.GraveyardEntry entry,
        GraveyardAction action, FigureCaster caster, Side recipient)
    {
        this.deck = deck;
        this.entry = entry;
        this.action = action;
        this.caster = caster;
        this.recipient = recipient;
    }

    public DeckCard DeckCard => entry.Card;

    public bool IsAvailable => deck && (action == GraveyardAction.ReturnToHand
        ? deck.CanReturnToHand(entry)
        : caster && deck.ContainsGraveyardEntry(entry) && caster.CanRevive(entry.Card, recipient));

    internal bool TryRecover()
    {
        if (!IsAvailable) return false;
        if (action == GraveyardAction.ReturnToHand) return deck.TryReturnToHand(entry);
        return deck.TryRecover(entry, card => caster.TryRevive(card, recipient));
    }
}
