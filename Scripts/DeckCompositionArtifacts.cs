using System;
using System.Linq;

public static class DeckCompositionArtifacts
{
    public static ArtifactInfo CompositionInfo(this Artifact item) => item switch
    {
        Artifact.Minimalist => new("Minimalist", 7, "+5 Mult per card below 52 in the full deck", "+5", "216284"),
        Artifact.Arsenal => new("Arsenal", 7, "+4 Mult per card above 52 in the full deck", "+4", "923450"),
        Artifact.RoyalCourt => new("Royal Court", 7, "+2 Mult per J, Q or K in the full deck", "+2", "85325d"),
        Artifact.AceDynasty => new("Ace Dynasty", 7, "+5 Mult per Ace in the full deck", "+5", "793c68"),
        Artifact.Numerology => new("Numerology", 6, "+5 points per 2–10 in the full deck", "+5", "455399"),
        Artifact.Runesmith => new("Runesmith", 7, "+4 Mult per card with a Rune in the full deck", "+4", "225f53"),
        Artifact.Enchanter => new("Enchanter", 7, "+3 Mult per Enhancement in the full deck", "+3", "51448b"),
        Artifact.EssenceMaster => new("Essence Master", 8, "+5 Mult per playing card with Essence", "+5", "87374b"),
        Artifact.Dominion => new("Dominion", 8, "×2 Mult if at least half the full deck shares a suit", "×2", "245779"),
        Artifact.Purity => new("Purity", 10, "×3 Mult if the full deck has only one suit", "×3", "85511d"),
        _ => null
    };
}

public partial class ScoreChallenge
{
    private readonly record struct DeckBonus(int Points = 0, int Mult = 0, int Factor = 1)
    {
        public ScorePreview Apply(ScorePreview score) => score with
        {
            CardPoints = ScoreMath.Add(score.CardPoints, Points),
            Multiplier = (score.Multiplier + Mult) * Factor
        };
    }

    // RunCards includes held, played and discarded cards. Count only permanent ranks and suits.
    private DeckBonus CompositionBonus(Artifact item) => item switch
    {
        Artifact.Minimalist => new(Mult: 5 * Math.Max(0, 52 - DeckSize)),
        Artifact.Arsenal => new(Mult: 4 * Math.Max(0, DeckSize - 52)),
        Artifact.RoyalCourt => new(Mult: 2 * RunCards.Count(c => c.Rank is Rank.Jack or Rank.Queen or Rank.King)),
        Artifact.AceDynasty => new(Mult: 5 * RunCards.Count(c => c.Rank == Rank.Ace)),
        Artifact.Numerology => new(Points: 5 * RunCards.Count(c => c.Rank is >= Rank.Two and <= Rank.Ten)),
        Artifact.Runesmith => new(Mult: 4 * RunCards.Count(c => c.Rune != Rune.None)),
        Artifact.Enchanter => new(Mult: 3 * RunCards.Sum(c => c.Enhancements.Count)),
        Artifact.EssenceMaster => new(Mult: 5 * RunCards.Count(c => c.Essence != Essence.None)),
        Artifact.Dominion => new(Factor: RunCards.GroupBy(c => c.Suit).Any(s => 2 * s.Count() >= DeckSize) ? 2 : 1),
        Artifact.Purity => new(Factor: DeckSize > 0 && RunCards.All(c => c.Suit == RunCards[0].Suit) ? 3 : 1),
        _ => throw new ArgumentOutOfRangeException(nameof(item))
    };

    internal string CompositionStatus(Artifact? item)
    {
        if (item?.CompositionInfo() == null) return null;
        var bonus = CompositionBonus(item.Value);
        return item switch
        {
            Artifact.Numerology => $"Current bonus: +{bonus.Points} points",
            Artifact.Dominion or Artifact.Purity => bonus.Factor == 1 ? "Inactive" : $"Current bonus: ×{bonus.Factor} Mult",
            _ => $"Current bonus: +{bonus.Mult} Mult"
        };
    }
}
