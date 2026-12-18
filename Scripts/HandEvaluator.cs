using System.Collections.Generic;
using System.Linq;

public static class HandEvaluator
{
    private static readonly Suit[] Suits = System.Enum.GetValues<Suit>();

    public static IEnumerable<Card> GetScoringCards(IReadOnlyList<Card> cards, string combination)
    {
        if (combination == "High Card")
            return cards.OrderByDescending(card => card.Rank).Take(1);

        if (combination == "Four of a Kind")
            return cards.GroupBy(card => card.Rank).First(group => group.Count() >= 4).Take(4);

        if (combination is "Pair" or "Two Pair" or "Three of a Kind")
        {
            return cards.GroupBy(card => card.Rank)
                .Where(group => group.Count() > 1)
                .SelectMany(group => group);
        }

        return cards;
    }

    public static string Evaluate(IReadOnlyList<Card> cards)
    {
        if (cards.Count == 0)
            return "Select cards";

        var groups = cards.GroupBy(card => card.Rank).ToList();
        int largestGroup = groups.Max(group => group.Count());
        int pairs = groups.Count(group => group.Count() == 2);

        // All five cards must share one possible suit, even if the first card is Wild.
        bool flush = cards.Count == 5 && Suits.Any(suit => cards.All(card => card.MatchesSuit(suit)));
        bool straight = false;
        bool royal = false;
        if (groups.Count == 5)
        {
            var ranks = groups.Select(group => (int)group.Key).Order().ToArray();
            // An ace can also be low in A-2-3-4-5.
            straight = ranks[4] - ranks[0] == 4 || ranks.SequenceEqual(new[] { 2, 3, 4, 5, 14 });
            royal = straight && flush && ranks[0] == 10;
        }

        if (royal) return "Royal Flush";
        if (straight && flush) return "Straight Flush";
        if (largestGroup >= 4) return "Four of a Kind";
        if (largestGroup == 3 && pairs == 1) return "Full House";
        if (flush) return "Flush";
        if (straight) return "Straight";
        if (largestGroup == 3) return "Three of a Kind";
        if (pairs == 2) return "Two Pair";
        if (pairs == 1) return "Pair";
        return "High Card";
    }
}
