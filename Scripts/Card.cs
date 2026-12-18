public enum Suit
{
    Spades, Hearts, Diamonds, Clubs
}

public enum Rank
{
    Two = 2, Three, Four, Five, Six, Seven, Eight, Nine, Ten,
    Jack, Queen, King, Ace
}

public class Card
{
    public Rank Rank { get; }
    public Suit Suit { get; }
    [System.Text.Json.Serialization.JsonInclude]
    public Suit? OriginalSuit { get; private set; }

    public Card WithSuit(Suit suit) => new Card(Rank, suit) { OriginalSuit = OriginalSuit ?? Suit };
    public int BasePoints { get; }

    public Card(Rank rank, Suit suit)
    {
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
