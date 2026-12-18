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

    public Deck(IEnumerable<Card> remainingCards)
    {
        _cards.AddRange(remainingCards);
    }

    public void InsertRandomly(Card card)
    {
        // Keep the relative order of cards already in the pile.
        _cards.Insert(Random.Shared.Next(_cards.Count + 1), card);
    }

    public void Shuffle()
    {
        // Fisher-Yates: choose a card for each position, starting at the end.
        for (int i = _cards.Count - 1; i > 0; i--)
        {
            int j = Random.Shared.Next(i + 1);
            (_cards[i], _cards[j]) = (_cards[j], _cards[i]);
        }
    }

    public List<Card> Deal(int count)
    {
        count = Math.Min(count, _cards.Count);
        var dealt = _cards.GetRange(0, count);
        _cards.RemoveRange(0, count);
        return dealt;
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
