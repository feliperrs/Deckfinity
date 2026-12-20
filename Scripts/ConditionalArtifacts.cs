public static class ConditionalArtifacts
{
    public static ArtifactInfo ConditionalInfo(this Artifact item) => item switch
    {
        Artifact.FirstStrike => new("First Strike", 7, "×2 Mult on the first play of each battle", "×2", "216284"),
        Artifact.Finisher => new("Finisher", 6, "×1.5 Mult if the enemy starts the play at 25% HP or less", "×1.5", "923450"),
        Artifact.Desperation => new("Desperation", 7, "×2 Mult with no discards left", "×2", "85325d"),
        Artifact.Patience => new("Patience", 6, "+4 Mult per remaining discard", "+4", "225f53"),
        Artifact.Precision => new("Precision", 6, "+20 Mult when playing exactly 2 cards", "+20", "455399"),
        Artifact.FullForce => new("Full Force", 5, "+80 points when playing 5 cards", "+80", "245779"),
        Artifact.Momentum => new("Momentum", 6, "+5 Mult per previous play this battle", "+5", "793c68"),
        Artifact.Adaptation => new("Adaptation", 7, "×1.5 Mult if the combination changes from the previous play", "×1.5", "51448b"),
        Artifact.Relentless => new("Relentless", 7, "×1.5 Mult if the combination repeats the previous play", "×1.5", "87374b"),
        Artifact.Underdog => new("Underdog", 8, "×2 Mult against bosses", "×2", "27617c"),
        _ => null
    };
}

// Snapshot before damage or resource spending. A discard never becomes a previous play.
public readonly record struct BattleContext(System.Numerics.BigInteger DamageDealt, int DiscardsRemaining,
    int PreviousPlays, string PreviousCombination, int PlaysRemaining = 0, bool HasDiscarded = false)
{
    public ScorePreview Apply(Artifact item, ScorePreview score, int playedCount, Enemy enemy)
    {
        decimal mult = score.Multiplier;
        return item switch
        {
            Artifact.FirstStrike when PreviousPlays == 0 => score with { Multiplier = mult * 2 },
            Artifact.Finisher when 4 * (enemy.Health - DamageDealt) <= enemy.Health =>
                score with { Multiplier = mult * 1.5m },
            Artifact.Desperation when DiscardsRemaining == 0 => score with { Multiplier = mult * 2 },
            Artifact.Patience => score with { Multiplier = mult + 4 * DiscardsRemaining },
            Artifact.Precision when playedCount == 2 => score with { Multiplier = mult + 20 },
            Artifact.FullForce when playedCount == 5 => score with { CardPoints = ScoreMath.Add(score.CardPoints, 80) },
            Artifact.Momentum => score with { Multiplier = mult + 5 * PreviousPlays },
            Artifact.Adaptation when PreviousCombination != null && PreviousCombination != score.Combination =>
                score with { Multiplier = mult * 1.5m },
            Artifact.Relentless when PreviousCombination == score.Combination =>
                score with { Multiplier = mult * 1.5m },
            Artifact.Underdog when enemy.Category == "Boss" => score with { Multiplier = mult * 2 },
            _ => score
        };
    }
}
