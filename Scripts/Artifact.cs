public enum Artifact { Ember, Mirror, Prism, Thorn }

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
        _ => throw new System.ArgumentOutOfRangeException(nameof(item))
    };

    public static ScorePreview Apply(this Artifact item, ScorePreview score) => item switch
    {
        Artifact.Ember => score with { HandBonus = score.HandBonus + 5 },
        Artifact.Mirror => score with { HandBonus = score.HandBonus * 2 },
        Artifact.Prism => score with { Multiplier = score.Multiplier + 1 },
        Artifact.Thorn when score.Combination == "Pair" => score with { HandBonus = score.HandBonus + 15 },
        _ => score
    };
}
