using System;
using System.Linq;

public partial class ScoreChallenge
{
    public void InitializeDeck(DeckKind kind, Func<int, int> roll = null)
    {
        if (!Enum.IsDefined(kind) || Number != 1 || Route.Count != 0 || Reward != null)
            throw new InvalidOperationException("A deck can only be selected before a new campaign.");
        ActiveDeck = new DeckProgress(kind);
        RunCards = DeckCatalog.StartingCards(kind).ToList();
        Consumables.Clear();
        if (kind == DeckKind.Arcane)
        {
            var pool = Enum.GetValues<Consumable>().Where(item => item.IsSpell() && item.IncludeInRoll()).ToArray();
            Consumables.Add(CardRarityCatalog.Pick(pool, CardRarityCatalog.Info, roll));
        }
    }
}
