using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Serialization;

public sealed record ArtifactProgress(Artifact Identity, int Level = 1, int Experience = 0,
    [property: JsonConverter(typeof(PrestigeJsonConverter))] BigInteger Prestige = default)
{
    [JsonIgnore] public decimal MultiplierBonus => Level / 5 * 0.10m;

    public bool IsValid() => Enum.IsDefined(Identity) && Prestige.Sign >= 0 && Level is >= 1 and <= ArtifactProgression.MaxLevel &&
        Experience >= 0 && (Level == ArtifactProgression.MaxLevel ? Experience == 0 : Experience < ArtifactProgression.RequiredExperience(Level));
}

public static class ArtifactProgression
{
    public const int MaxLevel = 100;
    public static IReadOnlyList<Artifact> Catalog { get; } = Enum.GetValues<Artifact>();

    public static int RequiredExperience(int level)
    {
        if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
        return level == MaxLevel ? 0 : 20 + 2 * (level - 1);
    }

    public static int VictoryExperience(int world, string category) => EquipmentProgression.VictoryExperience(world, category);

    public static ArtifactProgress AddExperience(ArtifactProgress artifact, int experience, out int applied)
    {
        if (artifact == null || !artifact.IsValid() || experience < 0) throw new ArgumentException("Invalid Artifact experience.");
        int level = artifact.Level;
        long remaining = (long)artifact.Experience + experience;
        while (level < MaxLevel && remaining >= RequiredExperience(level))
        {
            remaining -= RequiredExperience(level);
            level++;
        }
        applied = level == MaxLevel ? (int)(experience - remaining) : experience;
        return artifact with { Level = level, Experience = level == MaxLevel ? 0 : (int)remaining };
    }

    public static bool ValidCollection(IReadOnlyCollection<ArtifactProgress> artifacts) => artifacts != null &&
        artifacts.Count <= Catalog.Count && artifacts.All(artifact => artifact != null && artifact.IsValid()) &&
        artifacts.Select(artifact => artifact.Identity).Distinct().Count() == artifacts.Count;
}

public sealed record ArtifactExperienceGain(ArtifactProgress Before, ArtifactProgress After, int AppliedExperience)
{
    public bool IsValid(int grant) => Before != null && After != null && Before.IsValid() && After.IsValid() &&
        AppliedExperience >= 0 && ArtifactProgression.AddExperience(Before, grant, out int applied) == After && AppliedExperience == applied;
}

public sealed record ArtifactExperienceReceipt(int ExperiencePerArtifact, List<ArtifactExperienceGain> Gains)
{
    public bool IsValid() => ExperiencePerArtifact > 0 && Gains != null && Gains.Count <= ArtifactProgression.Catalog.Count &&
        Gains.All(gain => gain != null && gain.IsValid(ExperiencePerArtifact)) &&
        Gains.Select(gain => gain.Before.Identity).Distinct().Count() == Gains.Count;
}
