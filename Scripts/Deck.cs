using System;
using System.Collections.Generic;

public class Deck
{
    private readonly List<Card> _cards = new();

    public IReadOnlyList<Card> Cards => _cards;

    public Deck()
    {
        foreach (Suit suit in Enum.GetValues<Suit>())
        {
            foreach (Rank rank in Enum.GetValues<Rank>())
            {
                _cards.Add(new Card(rank, suit));
            }
        }
    }

    public int CountBySuit(Suit suit)
    {
        int count = 0;
        foreach (Card card in _cards)
        {
            if (card.Suit == suit)
                count++;
        }
        return count;
    }
}
