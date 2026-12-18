public enum Artifact { Ember, Mirror, Prism, Thorn, Crest, Tide, Crown, Echo, Bolt, Lens }

public record ArtifactInfo(string Name, int Price, string Effect, string Symbol, string Color)
{
    public int Resale => System.Math.Max(1, Price / 2);
}

public static class ArtifactCatalog
{
    public const int Capacity = 5;

    public static ArtifactInfo Info(this Artifact item) => item switch
    {
        Artifact.Ember => new("Ember", 5, "+5 hand bonus", "✦", "923d3b"),
        Artifact.Mirror => new("Mirror", 7, "Double hand bonus", "◇", "285a91"),
        Artifact.Prism => new("Prism", 8, "+1 multiplier", "△", "654292"),
        Artifact.Thorn => new("Thorn", 4, "Pair: +15 hand bonus", "♠", "126053"),
        Artifact.Crest => new("Crest", 4, "High Card: +10 bonus", "♜", "824833"),
        Artifact.Tide => new("Tide", 6, "Flush: +2 multiplier", "≈", "17617b"),
        Artifact.Crown => new("Crown", 6, "Full House: +3 multiplier", "♛", "674a23"),
        Artifact.Echo => new("Echo", 5, "Two Pair: +20 bonus", "◈", "793c68"),
        Artifact.Bolt => new("Bolt", 5, "Straight: +2 multiplier", "ϟ", "455399"),
        Artifact.Lens => new("Lens", 5, "Three of a Kind: +20 bonus", "◎", "30647a"),
        _ => throw new System.ArgumentOutOfRangeException(nameof(item))
    };

    public static ScorePreview Apply(this Artifact item, ScorePreview score) => item switch
    {
        Artifact.Ember => score with { HandBonus = score.HandBonus + 5 },
        Artifact.Mirror => score with { HandBonus = score.HandBonus * 2 },
        Artifact.Prism => score with { Multiplier = score.Multiplier + 1 },
        Artifact.Thorn when score.Combination == "Pair" => score with { HandBonus = score.HandBonus + 15 },
        Artifact.Crest when score.Combination == "High Card" => score with { HandBonus = score.HandBonus + 10 },
        Artifact.Tide when score.Combination == "Flush" => score with { Multiplier = score.Multiplier + 2 },
        Artifact.Crown when score.Combination == "Full House" => score with { Multiplier = score.Multiplier + 3 },
        Artifact.Echo when score.Combination == "Two Pair" => score with { HandBonus = score.HandBonus + 20 },
        Artifact.Bolt when score.Combination == "Straight" => score with { Multiplier = score.Multiplier + 2 },
        Artifact.Lens when score.Combination == "Three of a Kind" => score with { HandBonus = score.HandBonus + 20 },
        _ => score
    };
}
