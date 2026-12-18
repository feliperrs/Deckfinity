public enum Suit
{
    Spades, Hearts, Diamonds, Clubs
}

public enum Rank
{
    Two = 2, Three, Four, Five, Six, Seven, Eight, Nine, Ten,
    Jack, Queen, King, Ace
}

public enum Essence { None, Radiant, Ethereal, Iridescent }

public class Card
{
    public Rank Rank { get; }
    public Suit Suit { get; }
    [System.Text.Json.Serialization.JsonInclude]
    public Suit? OriginalSuit { get; private set; }

    public EnhancementSlots Enhancements { get; }
    public Rune Rune { get; }
    public Essence Essence { get; }
    public Card WithEssence(Essence essence) =>
        new Card(Rank, Suit, Enhancements, Rune, essence) { OriginalSuit = OriginalSuit };
    [System.Text.Json.Serialization.JsonIgnore]
    public int ScoringActivations => Rune == Rune.Echo ? 2 : 1;
    public PlayingCard RunCopy() => new(Rank, OriginalSuit ?? Suit, Enhancements, Rune, Essence);
    // Use the printed Suit for deck counts and MatchesSuit for gameplay effects.
    public bool MatchesSuit(Suit suit) => Suit == suit || Enhancements.Copies(Enhancement.Wild) > 0;
    [System.Text.Json.Serialization.JsonIgnore]
    public int ScoringPoints => BasePoints + 30 * Enhancements.Copies(Enhancement.Empowered)
        + (Essence == Essence.Radiant ? 50 : 0);
    [System.Text.Json.Serialization.JsonIgnore]
    public int BonusMultiplier => 4 * Enhancements.Copies(Enhancement.Arcane)
        + (Essence == Essence.Ethereal ? 10 : 0);
    public Card WithSuit(Suit suit) => new Card(Rank, suit, Enhancements, Rune, Essence) { OriginalSuit = OriginalSuit ?? Suit };
    public int BasePoints { get; }

    public Card(Rank rank, Suit suit, EnhancementSlots enhancements = default, Rune rune = Rune.None,
        Essence essence = Essence.None)
    {
        Rune = rune;
        Essence = essence;
        Enhancements = enhancements;
        Rank = rank;
        Suit = suit;
        BasePoints = rank switch
        {
            Rank.Ace => 11,
            Rank.Jack or Rank.Queen or Rank.King => 10,
            _ => (int)rank
        };
    }
}
