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
        ArtifactEssence.Radiant => score with { CardPoints = ScoreMath.Add(score.CardPoints, 50) },
        ArtifactEssence.Ethereal => score with { Multiplier = score.Multiplier + 10 },
        ArtifactEssence.Iridescent => score with { Multiplier = score.Multiplier * 1.5m },
        _ => score
    };
}

public partial class ScoreChallenge
{
    // Older saves keyed Essences by Artifact type. Copies need independent slots.
    [JsonInclude, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal Dictionary<Artifact, ArtifactEssence> ArtifactEssences { get; private set; }
    [JsonInclude] internal Dictionary<int, ArtifactEssence> SlotEssences { get; private set; } = new();

    internal ArtifactEssence EssenceAt(int index) => SlotEssences.GetValueOrDefault(index);
    public ArtifactEssence EssenceOf(Artifact item) => EssenceAt(Artifacts.IndexOf(item));

    private void RemapSlots(Func<int, int> map)
    {
        SlotEssences = SlotEssences.Where(pair => map(pair.Key) >= 0)
            .ToDictionary(pair => map(pair.Key), pair => pair.Value);
        DiscardCharges = DiscardCharges.Where(c => map(c.Slot) >= 0)
            .Select(c => c with { Slot = map(c.Slot) }).ToList();
    }

    private int PermanentArtifactSlots => ArtifactCatalog.Capacity + Bonus(Blessing.AncientVault) + MagicArtifactSlots;
    [JsonIgnore] public int ArtifactSlots => PermanentArtifactSlots
        + SlotEssences.Values.Count(value => value == ArtifactEssence.Abyssal);

    internal bool HasValidArtifacts() =>
        Artifacts != null && SlotEssences != null && Artifacts.All(item => Enum.IsDefined(item))
        && PermanentArtifactSlots >= 1 && ConsumableSlots >= 1
        && SlotEssences.All(pair => pair.Key >= 0 && pair.Key < Artifacts.Count
            && Enum.IsDefined(pair.Value) && pair.Value != ArtifactEssence.None)
        && Artifacts.Count <= ArtifactSlots && ValidEvolution()
        && SoldPenalties != null && SoldPenalties.All(item => item.HasBattlePenalty())
        && DiscardActions >= 0 && DiscardCharges != null && DiscardCharges.All(charge =>
            charge != null && charge.Units is >= 1 and <= 6 && charge.Slot >= 0 && charge.Slot < Artifacts.Count && Artifacts[charge.Slot] == charge.Owner
            && Artifacts.Contains(charge.Effect) && charge.Effect.DiscardInfo() != null)
        && (ChameleonRank == null || (Artifacts.Contains(Artifact.Chameleon) && Enum.IsDefined(ChameleonRank.Value)));

    public bool TrySetArtifactEssence(Artifact item, ArtifactEssence essence) =>
        SetEssenceAt(Artifacts.IndexOf(item), essence);

    internal bool SetEssenceAt(int index, ArtifactEssence essence)
    {
        if (index < 0 || index >= Artifacts.Count || !Enum.IsDefined(essence) || EssenceAt(index) == essence)
            return false;
        if (EssenceAt(index) == ArtifactEssence.Abyssal && Artifacts.Count >= ArtifactSlots)
            return false;
        if (essence == ArtifactEssence.None) SlotEssences.Remove(index);
        else SlotEssences[index] = essence;
        return true;
    }
}
