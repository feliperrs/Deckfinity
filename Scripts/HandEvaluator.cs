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

    private static readonly string[] StrongestFirst =
    [
        "Royal Flush", "Straight Flush", "Four of a Kind", "Full House", "Flush",
        "Straight", "Three of a Kind", "Two Pair", "Pair", "High Card"
    ];

    public static string Evaluate(IReadOnlyList<Card> cards) => Evaluate(cards, out _);

    public static string Evaluate(IReadOnlyList<Card> cards, out HashSet<string> patterns)
    {
        patterns = new HashSet<string>();
        if (cards.Count == 0)
            return "Select cards";

        var groups = cards.GroupBy(card => card.Rank).ToList();
        int largestGroup = groups.Max(group => group.Count());
        int pairedRanks = groups.Count(group => group.Count() >= 2);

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

        // A pattern triggers once per play, even if several subsets qualify.
        patterns.Add("High Card");
        if (largestGroup >= 2) patterns.Add("Pair");
        if (pairedRanks >= 2) patterns.Add("Two Pair");
        if (largestGroup >= 3) patterns.Add("Three of a Kind");
        if (straight) patterns.Add("Straight");
        if (flush) patterns.Add("Flush");
        if (largestGroup >= 3 && pairedRanks >= 2) patterns.Add("Full House");
        if (largestGroup >= 4) patterns.Add("Four of a Kind");
        if (straight && flush) patterns.Add("Straight Flush");
        if (royal) patterns.Add("Royal Flush");
        return StrongestFirst.First(patterns.Contains);
    }
}
