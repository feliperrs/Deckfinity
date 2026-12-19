public static class SynergyArtifacts
{
    public static ArtifactInfo SynergyInfo(this Artifact item) => item switch
    {
        Artifact.Brotherhood => new("Brotherhood", 6, "+3 Mult per other Artifact", "+3", "216284"),
        Artifact.Collective => new("Collective", 6, "+25 points per other Artifact", "+25", "225f53"),
        Artifact.Harmony => new("Harmony", 8, "×1.5 Mult with all Artifact slots full", "×1.5", "51448b"),
        Artifact.LoneWolf => new("Lone Wolf", 7, "×3 Mult if this is your only Artifact", "×3", "923450"),
        Artifact.Conduit => new("Conduit", 5, "+5 Mult per adjacent Artifact", "+5", "455399"),
        Artifact.EssenceCollector => new("Essence Collector", 7, "+4 Mult per other Artifact with Essence", "+4", "793c68"),
        Artifact.DivineConnection => new("Divine Connection", 8, "×1.5 Mult with 3+ Artifacts with Essence", "×1.5", "85325d"),
        _ => null
    };
}

public partial class ScoreChallenge
{
    private ScorePreview ApplySynergy(Artifact item, ScorePreview score)
    {
        int others = Artifacts.Count - 1;
        decimal mult = score.Multiplier;
        switch (item)
        {
            case Artifact.Brotherhood:
                mult += 3 * others;
                break;
            case Artifact.Collective:
                return score with { CardPoints = score.CardPoints + 25 * others };
            case Artifact.Harmony when Artifacts.Count == ArtifactSlots:
            case Artifact.DivineConnection when ArtifactEssences.Count >= 3:
                mult *= 1.5m;
                break;
            case Artifact.LoneWolf when others == 0:
                mult *= 3;
                break;
            case Artifact.Conduit:
                int index = Artifacts.IndexOf(item);
                if (index > 0) mult += 5;
                if (index < others) mult += 5;
                break;
            case Artifact.EssenceCollector:
                int enchantedOthers = ArtifactEssences.Count - (ArtifactEssences.ContainsKey(item) ? 1 : 0);
                mult += 4 * enchantedOthers;
                break;
        }
        return score with { Multiplier = mult };
    }
}
