using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public enum ArtifactEssence { None, Radiant, Ethereal, Iridescent, Abyssal }

public static class ArtifactEssenceEffects
{
    public static string Description(this ArtifactEssence essence) => essence switch
    {
        ArtifactEssence.Radiant => "Radiant · +50 points per hand",
        ArtifactEssence.Ethereal => "Ethereal · +10 multiplier per hand",
        ArtifactEssence.Iridescent => "Iridescent · ×1.5 multiplier per hand",
        ArtifactEssence.Abyssal => "Abyssal · +1 Artifact slot",
        _ => ""
    };

    public static ScorePreview Apply(this ArtifactEssence essence, ScorePreview score) => essence switch
    {
        ArtifactEssence.Radiant => score with { CardPoints = score.CardPoints + 50 },
        ArtifactEssence.Ethereal => score with { Multiplier = score.Multiplier + 10 },
        ArtifactEssence.Iridescent => score with { Multiplier = score.Multiplier * 1.5m },
        _ => score
    };
}

public partial class ScoreChallenge
{
    // Artifacts are unique in a run. Keying by item keeps the Essence attached when reordered.
    [JsonInclude] internal Dictionary<Artifact, ArtifactEssence> ArtifactEssences { get; private set; } = new();

    public ArtifactEssence EssenceOf(Artifact item) => ArtifactEssences.GetValueOrDefault(item);

    [JsonIgnore] public int ArtifactSlots => ArtifactCatalog.Capacity + Bonus(Blessing.AncientVault)
        + ArtifactEssences.Values.Count(value => value == ArtifactEssence.Abyssal);

    internal bool HasValidArtifacts() =>
        Artifacts != null && ArtifactEssences != null && Artifacts.All(item => Enum.IsDefined(item))
        && Artifacts.Distinct().Count() == Artifacts.Count
        && ArtifactEssences.All(pair => Artifacts.Contains(pair.Key)
            && Enum.IsDefined(pair.Value) && pair.Value != ArtifactEssence.None)
        && Artifacts.Count <= ArtifactSlots && ValidEvolution()
        && SoldPenalties != null && SoldPenalties.All(item => item.HasBattlePenalty())
        && DiscardActions >= 0 && DiscardCharges != null && DiscardCharges.All(charge =>
            charge != null && charge.Units is >= 1 and <= 5 && Artifacts.Contains(charge.Owner)
            && Artifacts.Contains(charge.Effect) && charge.Effect.DiscardInfo() != null)
        && (ChameleonRank == null || (Artifacts.Contains(Artifact.Chameleon) && Enum.IsDefined(ChameleonRank.Value)));

    public bool TrySetArtifactEssence(Artifact item, ArtifactEssence essence)
    {
        if (!Artifacts.Contains(item) || !Enum.IsDefined(essence) || EssenceOf(item) == essence)
            return false;
        if (EssenceOf(item) == ArtifactEssence.Abyssal && Artifacts.Count >= ArtifactSlots)
            return false;
        if (essence == ArtifactEssence.None) ArtifactEssences.Remove(item);
        else ArtifactEssences[item] = essence;
        return true;
    }
}
