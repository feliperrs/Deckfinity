using System;
using System.Collections.Generic;
using System.Linq;

public record ScorePreview(string Combination, decimal CardPoints, decimal HandBonus, decimal Multiplier)
{
    public decimal DeckFactor { get; init; } = 1m;
    public decimal PlayerFactor { get; init; } = 1m;
    public EndlessScoreFactors EndlessFactors { get; init; }
    public System.Numerics.BigInteger TotalAmount => EndlessFactors == null
        ? new System.Numerics.BigInteger(Total)
        : EndlessCampaign.Damage(CardPoints, HandBonus, Multiplier, EndlessFactors);
    public decimal Total => decimal.Truncate(ScoreMath.Multiply(
        ScoreMath.Multiply(ScoreMath.Multiply(ScoreMath.Add(CardPoints, HandBonus), Multiplier), DeckFactor), PlayerFactor));
}

internal static class ScoreMath
{
    public static int ClampCoins(long value) => (int)Math.Clamp(value, 0, int.MaxValue);

    public static decimal Add(decimal left, decimal right)
    {
        try { return left + right; }
        catch (OverflowException) { return left > 0 ? decimal.MaxValue : decimal.MinValue; }
    }

    public static decimal Multiply(decimal left, decimal right)
    {
        try { return left * right; }
        catch (OverflowException)
        {
            return Math.Sign(left) == Math.Sign(right) ? decimal.MaxValue : decimal.MinValue;
        }
    }
}

public static class ScoreCalculator
{
    public static ScorePreview Calculate(IReadOnlyList<Card> cards, out HashSet<string> patterns)
        => Calculate(cards, default, out patterns, out _);

    public static ScorePreview Calculate(IReadOnlyList<Card> cards, HandRules rules,
        out HashSet<string> patterns, out Card[] scoringCards)
    {
        string combination = HandEvaluator.Evaluate(cards, rules, out patterns, out scoringCards);
        return Calculate(combination, scoringCards);
    }

    internal static ScorePreview Calculate(string combination, Card[] scoringCards, ActivationPlan plan = null, ScoreChallenge challenge = null)
    {
        if (scoringCards.Length == 0)
            return new ScorePreview(combination, 0, 0, 0);

        var (bonus, multiplier) = combination switch
        {
            "High Card" => (5, 1),
            "Pair" => (10, 2),
            "Two Pair" => (20, 2),
            "Three of a Kind" => (30, 3),
            "Straight" => (35, 4),
            "Flush" => (40, 4),
            "Full House" => (50, 5),
            "Four of a Kind" => (70, 7),
            "Straight Flush" => (100, 10),
            "Royal Flush" => (150, 15),
            _ => throw new System.InvalidOperationException($"Unknown combination: {combination}")
        };

        decimal points = 0;
        foreach (var card in scoringCards)
        {
            int count = plan?.Count(card) ?? card.ScoringActivations;
            points = ScoreMath.Add(points, ScoreMath.Multiply(challenge?.ScoringPointsOf(card) ?? card.ScoringPoints, count));
            multiplier += card.BonusMultiplier * count;
        }
        return new ScorePreview(combination, points, bonus, multiplier);
    }
}
