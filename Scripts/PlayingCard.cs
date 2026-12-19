using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

// Shop offers compare by rank and suit. Each physical copy in a battle needs its own identity.
public readonly record struct PlayingCard(Rank Rank, Suit Suit, EnhancementSlots Enhancements = default,
    Rune Rune = Rune.None, Essence Essence = Essence.None)
{
    public const int Price = 3;
    public const int OfferPercent = 25;
    public bool IsValid() => Enum.IsDefined(Rank) && Enum.IsDefined(Suit) && Enhancements.IsValid() && Enum.IsDefined(Rune)
        && Enum.IsDefined(Essence);
    public Card CreateCopy() => new(Rank, Suit, Enhancements, Rune, Essence);

    public string ShortName()
    {
        string rank = Rank >= Rank.Jack ? Rank.ToString()[..1] : ((int)Rank).ToString();
        return rank + (Suit switch { Suit.Spades => "♠", Suit.Hearts => "♥", Suit.Clubs => "♣", _ => "♦" });
    }

    public static readonly IReadOnlyList<PlayingCard> Standard =
        (from suit in Enum.GetValues<Suit>()
         from rank in Enum.GetValues<Rank>()
         select new PlayingCard(rank, suit)).ToArray();
}

public partial class ScoreChallenge
{
    [JsonInclude, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal List<PlayingCard> ExtraCards { get; private set; }
    [JsonInclude] internal List<PlayingCard> RunCards { get; private set; } = new(PlayingCard.Standard);
    [JsonIgnore] public int DeckSize => RunCards.Count;
    [JsonIgnore] public bool PlayingCardsUnlocked => BlessingPurchased && WorldBlessing == Blessing.OpenMarket;

    public Deck CreateDeck() => new(RunCards.Select(card => card.CreateCopy()));

    public bool TryBuyCard(PlayingCard card)
    {
        if (!PlayingCardsUnlocked || CurrentShop == null || CurrentShop.Opening != null ||
            Coins < CardPrice(PlayingCard.Price) || !card.IsValid()) return false;
        int index = CurrentShop.Find(new ShopOffer(Playing: card));
        if (index < 0) return false;
        PayForPurchase(CardPrice(PlayingCard.Price));
        AcquirePlayingCard(card);
        CurrentShop.MarkSold(index);
        return true;
    }
}
