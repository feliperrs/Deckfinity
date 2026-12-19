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
        => Evaluate(cards, default, out patterns, out _);

    private static bool IsStraight(int[] sorted, HandRules rules)
    {
        int step = rules.Leapfrog ? 2 : 1;
        int gaps = 0;
        for (int i = 1; i < sorted.Length; i++)
        {
            int distance = sorted[i] - sorted[i - 1];
            if (distance == 0) return false;
            if (distance > step) gaps++;
        }
        if (gaps == 0) return true;
        // A circular run may leave one gap outside the sequence. Without Infinity,
        // only an Ace at the low end can bridge the end of the rank list.
        if (gaps != 1 || sorted[0] + 13 - sorted[^1] > step) return false;
        return rules.Infinity || (sorted[^1] == 14 && sorted[^1] - sorted[^2] > step);
    }

    public static string Evaluate(IReadOnlyList<Card> cards, HandRules rules,
        out HashSet<string> patterns, out Card[] scoring)
    {
        patterns = new HashSet<string>();
        scoring = [];
        if (cards.Count == 0)
            return "Select cards";

        var groups = cards.GroupBy(card => card.Rank).ToList();
        int largestGroup = groups.Max(group => group.Count());
        int pairedRanks = groups.Count(group => group.Count() >= 2);

        Card[] flush = null, straight = null, straightFlush = null;
        bool royal = false;
        void Inspect(Card[] subset)
        {
            bool suited = (subset.Length == 5 || rules.Chromatic) &&
                Suits.Any(suit => subset.All(card => rules.MatchesSuit(card, suit)));
            var ranks = subset.Select(card => (int)card.Rank).Order().ToArray();
            bool consecutive = (subset.Length == 5 || rules.Shortcut) && IsStraight(ranks, rules);
            if (suited) flush ??= subset;
            if (consecutive) straight ??= subset;
            if (suited && consecutive)
            {
                straightFlush ??= subset;
                royal |= ranks.SequenceEqual(new[] { 10, 11, 12, 13, 14 });
            }
        }

        // Prefer five cards. For competing four-card subsets, omit the lowest rank first.
        if (cards.Count == 5) Inspect(cards.ToArray());
        if (rules.Chromatic || rules.Shortcut)
        {
            if (cards.Count == 4) Inspect(cards.ToArray());
            if (cards.Count == 5 && straightFlush == null)
                foreach (int skip in Enumerable.Range(0, 5).OrderBy(i => cards[i].Rank))
                    Inspect(cards.Where((_, i) => i != skip).ToArray());
        }

        // A pattern triggers once per play, even if several subsets qualify.
        patterns.Add("High Card");
        if (largestGroup >= 2) patterns.Add("Pair");
        if (pairedRanks >= 2) patterns.Add("Two Pair");
        if (largestGroup >= 3) patterns.Add("Three of a Kind");
        if (straight != null) patterns.Add("Straight");
        if (flush != null) patterns.Add("Flush");
        if (largestGroup >= 3 && pairedRanks >= 2) patterns.Add("Full House");
        if (largestGroup >= 4) patterns.Add("Four of a Kind");
        if (straightFlush != null) patterns.Add("Straight Flush");
        if (royal) patterns.Add("Royal Flush");
        string result = StrongestFirst.First(patterns.Contains);
        scoring = result switch
        {
            "Royal Flush" or "Straight Flush" => straightFlush,
            "Straight" => straight,
            "Flush" => flush,
            _ => GetScoringCards(cards, result).ToArray()
        };
        return result;
    }
}
