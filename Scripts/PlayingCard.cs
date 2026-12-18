using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

// Shop offers compare by rank and suit. Each physical copy in a battle needs its own identity.
public readonly record struct PlayingCard(Rank Rank, Suit Suit)
{
    public const int Price = 3;
    public const int OfferPercent = 25;
    public bool IsValid() => Enum.IsDefined(Rank) && Enum.IsDefined(Suit);
    public Card CreateCopy() => new(Rank, Suit);

    public static readonly IReadOnlyList<PlayingCard> Standard =
        (from suit in Enum.GetValues<Suit>()
         from rank in Enum.GetValues<Rank>()
         select new PlayingCard(rank, suit)).ToArray();
}

public partial class ScoreChallenge
{
    [JsonInclude] internal List<PlayingCard> ExtraCards { get; private set; } = new();
    [JsonIgnore] public int DeckSize => PlayingCard.Standard.Count + ExtraCards.Count;
    [JsonIgnore] public bool PlayingCardsUnlocked => BlessingPurchased && WorldBlessing == Blessing.OpenMarket;

    public Deck CreateDeck() => new(PlayingCard.Standard.Concat(ExtraCards).Select(card => card.CreateCopy()));

    public bool TryBuyCard(PlayingCard card)
    {
        if (!PlayingCardsUnlocked || CurrentShop == null || CurrentShop.Opening != null ||
            Coins < PlayingCard.Price || !card.IsValid()) return false;
        int index = CurrentShop.Find(new ShopOffer(Playing: card));
        if (index < 0) return false;
        Coins -= PlayingCard.Price;
        ExtraCards.Add(card);
        CurrentShop.MarkSold(index);
        return true;
    }
}
