using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public readonly record struct EvolutionBonus(int Points = 0, int Mult = 0, decimal Factor = 1m)
{
    public ScorePreview Apply(ScorePreview score) => score with
    {
        HandBonus = score.HandBonus + Points,
        Multiplier = (score.Multiplier + Mult) * Factor
    };
}

public static class EvolvingArtifacts
{
    public static ArtifactInfo EvolutionInfo(this Artifact item) => item switch
    {
        Artifact.Bloodlust => new("Bloodlust", 6, "+2 Mult per enemy defeated", "▲", "923450"),
        Artifact.Scholar => new("Scholar", 6, "+10 pts per Constellation used", "★", "493676"),
        Artifact.Hoarder => new("Hoarder", 6, "+1 Mult per pack opened", "◆", "875029"),
        Artifact.Executioner => new("Executioner", 8, "+1 to +10 Mult per card destroyed", "†", "732749"),
        Artifact.DivineFavor => new("Divine Favor", 8, "×1 plus 0.25 per Blessing bought", "♛", "80571f"),
        Artifact.Survivor => new("Survivor", 7, "+20 pts per win without discards", "✦", "18605d"),
        Artifact.ArcaneMastery => new("Arcane Mastery", 7, "+2 Mult per Spell used while owned", "+2", "51448b"),
        Artifact.DarkGrimoire => new("Dark Grimoire", 8, "×1 Mult, rising by 0.25 per Forbidden Magic used while owned", "×", "702342"),
        _ => null
    };
}

public partial class ScoreChallenge
{
    // Count successful events during this ownership period, independent of slot order.
    [JsonInclude] internal Dictionary<Artifact, int> EvolutionCounts { get; private set; } = new();

    private bool ValidEvolution() => EvolutionCounts != null && EvolutionCounts.All(pair =>
        Artifacts.Contains(pair.Key) && pair.Key.EvolutionInfo() != null && pair.Value > 0);

    private void Grow(Artifact item, int count = 1)
    {
        if (count > 0 && Artifacts.Contains(item))
        {
            EvolutionCounts[item] = EvolutionCounts.GetValueOrDefault(item) + count;
            AddStat("Artifacts", item, "Evolution events", count);
        }
    }

    public EvolutionBonus EvolutionOf(Artifact item)
    {
        int count = EvolutionCounts.GetValueOrDefault(item);
        return item switch
        {
            Artifact.Bloodlust => new(Mult: 2 * count),
            Artifact.Scholar => new(Points: 10 * count),
            Artifact.Hoarder => new(Mult: count),
            // The first ten destructions grant 1 + 2 + ... + 10, then 10 each.
            Artifact.Executioner => new(Mult: count <= 10 ? count * (count + 1) / 2 : 55 + (count - 10) * 10),
            Artifact.DivineFavor => new(Factor: 1m + 0.25m * count),
            Artifact.Survivor => new(Points: 20 * count),
            Artifact.ArcaneMastery => new(Mult: 2 * count),
            Artifact.DarkGrimoire => new(Factor: 1m + 0.25m * count),
            _ => throw new ArgumentOutOfRangeException(nameof(item))
        };
    }

    public string EvolutionLabel(Artifact item)
    {
        if (item.EvolutionInfo() == null) return null;
        var bonus = EvolutionOf(item);
        return item switch
        {
            Artifact.DivineFavor or Artifact.DarkGrimoire => FormattableString.Invariant($"×{bonus.Factor:0.##} Mult"),
            Artifact.Scholar or Artifact.Survivor => $"+{bonus.Points} pts",
            _ => $"+{bonus.Mult} Mult"
        };
    }
}
