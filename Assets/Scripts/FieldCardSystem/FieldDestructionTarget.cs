using System.Collections.Generic;
using TCG;
using UnityEngine;
using Side = SpecialMoveController.ActiveSide;

// Identifies one placement. Several placements can share the same card asset.
public abstract class FieldDestructionTarget : ICardSelectionTarget
{
    public FieldCard Card { get; protected set; }
    public DeckCard DeckCard { get; protected set; }
    public abstract bool IsTrap { get; }
    public abstract bool IsAvailable { get; }
    public abstract int Position { get; }
    public abstract int LifePoints { get; }
    public abstract bool TryDestroy();

    public static List<FieldDestructionTarget> GetTargets(Side targetOwner, bool includeFields, bool includeTraps)
    {
        var result = new List<FieldDestructionTarget>();
        var p1 = FieldCardController.instance;
        var p2 = FieldCardController_P2.instance;
        bool first = targetOwner == Side.P1;
        if (first ? !p1 : !p2) return result;

        if (includeFields)
        {
            var cards = first ? p1.ActiveFieldCard : p2.ActiveFieldCard;
            var slots = first ? p1.FieldCardSlot : p2.FieldCardSlot;
            if (cards != null && slots != null)
            {
                for (int i = 0; i < Mathf.Min(cards.Length, slots.Length); i++)
                {
                    if (!cards[i] || !slots[i] || !slots[i].activeInHierarchy) continue;
                    if (!slots[i].TryGetComponent(out FieldCardPlaceHolder holder)) continue;
                    var target = new Artifact(targetOwner, cards[i], holder, i);
                    if (target.IsAvailable) result.Add(target);
                }
            }
        }

        if (includeTraps)
        {
            var traps = first ? p1.PlacedTraps : p2.PlacedTraps;
            foreach (var trap in traps.Entries)
                if (trap.IsAvailable) result.Add(trap);
        }
        return result;
    }

    private sealed class Artifact : FieldDestructionTarget
    {
        private readonly Side owner;
        private readonly FieldCardPlaceHolder holder;
        private readonly uint revision;
        private readonly int slot;

        internal Artifact(Side owner, FieldCard card, FieldCardPlaceHolder holder, int slot)
        {
            this.owner = owner;
            this.holder = holder;
            this.slot = slot;
            revision = holder.PlacementVersion;
            Card = card;
            if (holder.TryGetComponent(out DeckCardDisplay display) && display.card && display.card.FieldCardData == card)
                DeckCard = display.card;
        }

        public override bool IsTrap => false;
        public override int Position => slot + 1;
        public override int LifePoints => holder ? holder.current_lifePoints : 0;
        public override bool IsAvailable
        {
            get
            {
                if (!holder || !holder.gameObject.activeInHierarchy || LifePoints <= 0 ||
                    holder.PlacementVersion != revision || !Card || Card.used_as_trap) return false;

                if (owner == Side.P1)
                    return FieldCaster.instance && Card != FieldCaster.instance.Empty_PlaceHolder_FieldEffect &&
                        !FieldCaster.instance.IsRemovalPending(slot);
                return FieldCaster_P2.instance && Card != FieldCaster_P2.instance.Empty_PlaceHolder_FieldEffect &&
                    !FieldCaster_P2.instance.IsRemovalPending(slot);
            }
        }

        public override bool TryDestroy()
        {
            if (!IsAvailable) return false;
            if (owner == Side.P1) FieldCaster.instance.DeactivateFieldCardSlotP1_Instant(slot);
            else FieldCaster_P2.instance.DeactivateFieldCardSlotP2_Instant(slot);
            return true;
        }
    }
}

// Keeps the serialized FieldCard list and each concrete trap (including duplicate cards)
// in the same order. Expiry, triggered actions and selected destruction remove the same entry.
internal sealed class TrapPlacements
{
    internal sealed class Trap : FieldDestructionTarget
    {
        private readonly TrapPlacements placements;
        private readonly TrapCardDisplay crystal;
        private bool removed;

        internal Trap(TrapPlacements placements, FieldCard card, DeckCard deckCard, TrapCardDisplay crystal)
        {
            this.placements = placements;
            this.crystal = crystal;
            Card = card;
            DeckCard = deckCard;
            if (crystal) crystal.Placement = this;
        }

        public override bool IsTrap => true;
        internal Side Owner => placements.owner;
        internal bool CanTrigger => !removed && Card;
        public override bool IsAvailable => CanTrigger && crystal && crystal.gameObject.activeInHierarchy && crystal.lifepoints > 0;
        public override int Position => placements.entries.IndexOf(this) + 1;
        public override int LifePoints => crystal ? crystal.lifepoints : 0;
        public override bool TryDestroy() => IsAvailable && Remove(triggered: false);

        internal bool Remove(bool triggered)
        {
            int index = placements.entries.IndexOf(this);
            if (index < 0) return false;
            removed = true;
            placements.entries.RemoveAt(index);
            placements.cards.RemoveAt(index);
            if (DeckCard) PlayerDeck.ForSide(Owner)?.AddToGraveyard(DeckCard);
            if (crystal) crystal.RemoveCrystal(triggered);
            return true;
        }
    }

    private readonly List<Trap> entries = new List<Trap>();
    private readonly List<FieldCard> cards;
    private readonly Side owner;
    internal IReadOnlyList<Trap> Entries => entries;

    internal TrapPlacements(List<FieldCard> cards, Side owner)
    {
        this.cards = cards;
        this.owner = owner;
        foreach (var card in cards)
            entries.Add(new Trap(this, card, null, card ? FindCrystal() : null));
    }

    internal void Add(FieldCard card, DeckCard deckCard)
    {
        var crystal = FindCrystal();
        cards.Add(card);
        entries.Add(new Trap(this, card, deckCard, crystal));
    }

    private TrapCardDisplay FindCrystal()
    {
        var handler = TrapCardHandler.instance;
        return handler ? handler.GetOrSpawnUnboundCrystal(owner) : null;
    }
}
