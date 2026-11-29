using UnityEngine;

namespace TCG
{
    [DisallowMultipleComponent]
    public class SpellCaster : MonoBehaviour
    {
        [SerializeField] private SpecialMoveController specialMoveController;

        private void Reset()
        {
            if (!specialMoveController)
                specialMoveController = FindObjectOfType<SpecialMoveController>(includeInactive: true);
        }

        public bool CanCast(DeckCard card)
        {
            return card && card.IsSpell && card.SpecialMoveData != null;
        }

        public void Cast(DeckCard card) => Cast(card, null);

        public void Cast(DeckCard card, SpecialMoveController.ActiveSide? owner)
            => Cast(card, owner, null);

        internal void Cast(DeckCard card, SpecialMoveController.ActiveSide? owner, DeckCardDisplay flight)
        {
            if (!CanCast(card)) { Debug.LogWarning("[SpellCaster] Invalid card/spell"); return; }
            var side = owner ?? specialMoveController.activeSide;
            var deck = PlayerDeck.ForSide(side);
            // The resolving spell cannot select itself, even if its move waits for player input.
            specialMoveController.PlayDeckSpell(card, side, () =>
            {
                if (deck) deck.AddToGraveyard(card);
            }, flight);
        }
    }
}

