using System;
using System.Collections.Generic;
using System.Linq;

public readonly record struct CardOutcome(int Multiplier, int Coins, bool Breaks);

// One set of rolls per committed play. The preview never creates this object.
public sealed class PlayEffects
{
    private readonly Dictionary<Card, CardOutcome> _outcomes = new();
    public CardOutcome this[Card card] => _outcomes.GetValueOrDefault(card);
    public int Multiplier => _outcomes.Values.Sum(effect => effect.Multiplier);
    public int Coins => _outcomes.Values.Sum(effect => effect.Coins);

    public PlayEffects(IEnumerable<Card> scoringCards, Func<int, int> roll)
    {
        foreach (var card in scoringCards)
        {
            int multiplier = 0, coins = card.Rune == Rune.Wealth ? RuneCatalog.WealthCoins : 0;
            var slots = card.Enhancements;
            for (int i = 0; i < slots.Copies(Enhancement.Lucky); i++)
            {
                if (roll(100) < 20) multiplier += 20;
                if (roll(100) < 5) coins += 20;
            }
            bool breaks = slots.Copies(Enhancement.Crystal) > 0 && roll(100) < 25;
            _outcomes.Add(card, new(multiplier, coins, breaks));
        }
    }
}

public partial class ScoreChallenge
{
    public void ApplyPlayEffects(PlayEffects effects, IReadOnlyList<Card> played, List<Card> history)
    {
        Coins += effects.Coins;
        foreach (var card in played)
        {
            if (effects[card].Breaks)
                RunCards.Remove(card.RunCopy());
            else
                history.Add(card);
        }
    }
}
