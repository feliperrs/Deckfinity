using System;
using System.Text.Json.Serialization;

public static class RuleArtifacts
{
    public static ArtifactInfo RuleInfo(this Artifact item) => item switch
    {
        Artifact.Chromatic => new("Chromatic", 8, "Flush needs only 4 cards", "4", "176779"),
        Artifact.Shortcut => new("Shortcut", 8, "Straight needs only 4 cards", "4", "835033"),
        Artifact.Leapfrog => new("Leapfrog", 9, "Skip one rank per Straight gap", "+2", "246547"),
        Artifact.Duality => new("Duality", 10, "Same-color suits count as both", "♥ ♠", "873655"),
        Artifact.RoyalBlood => new("Royal Blood", 9, "All cards trigger face bonuses", "♛", "863344"),
        Artifact.Wildcard => new("Wildcard", 9, "Aces match every suit", "A", "51448b"),
        Artifact.Infinity => new("Infinity", 9, "Straights wrap past Ace", "∞", "304984"),
        Artifact.Chameleon => new("Chameleon", 8, "Choose a rank to match every suit", "?", "186456"),
        _ => null
    };
}

public partial class ScoreChallenge
{
    [JsonInclude] public Rank? ChameleonRank { get; private set; }
    [JsonIgnore] public bool NeedsRankChoice => ChameleonRank == null && Artifacts.Contains(Artifact.Chameleon);

    public bool ChooseChameleonRank(Rank rank)
    {
        if (!NeedsRankChoice || !Enum.IsDefined(rank)) return false;
        ChameleonRank = rank;
        return true;
    }

    [JsonIgnore] public HandRules Rules => new(
        Artifacts.Contains(Artifact.Chromatic), Artifacts.Contains(Artifact.Shortcut),
        Artifacts.Contains(Artifact.Leapfrog), Artifacts.Contains(Artifact.Infinity),
        Artifacts.Contains(Artifact.Duality), Artifacts.Contains(Artifact.RoyalBlood),
        Artifacts.Contains(Artifact.Wildcard), ChameleonRank);
}

public readonly record struct HandRules(bool Chromatic, bool Shortcut, bool Leapfrog, bool Infinity,
    bool Duality, bool RoyalBlood, bool Wildcard, Rank? ChameleonRank)
{
    private static bool IsRed(Suit suit) => suit is Suit.Hearts or Suit.Diamonds;

    public bool IsFace(Card card) => RoyalBlood || card.Rank is Rank.Jack or Rank.Queen or Rank.King;

    public bool MatchesSuit(Card card, Suit suit) =>
        card.MatchesSuit(suit) || card.Rank == ChameleonRank ||
        (Wildcard && card.Rank == Rank.Ace) || (Duality && IsRed(card.Suit) == IsRed(suit));
}
