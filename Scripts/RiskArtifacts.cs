using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

public static class RiskArtifacts
{
    public static ArtifactInfo RiskInfo(this Artifact item) => item switch
    {
        Artifact.GlassCannon => new("Glass Cannon", 8, "×3 Mult, −2 plays", "×3", "27617c"),
        Artifact.Greed => new("Greed", 8, "Double victory coins, −2 discards", "×2", "85511d"),
        Artifact.Overload => new("Overload", 7, "+3 hand size, −1 play", "+3", "246056"),
        Artifact.LastResort => new("Last Resort", 8, "×5 Mult on last play, −2 discards", "×5", "8e3740"),
        Artifact.BloodPact => new("Blood Pact", 8, "Pay 2 coins for +50 Mult if able", "+50", "772544"),
        Artifact.CursedCrown => new("Cursed Crown", 8, "×2.5 Mult, −2 hand size", "×2.5", "613481"),
        Artifact.ForbiddenKnowledge => new("Forbidden Knowledge", 9,
            "Double levels from Constellations, +25% prices", "+25%", "423881"),
        Artifact.SoulEater => new("Soul Eater", 9, "×4 Mult, destroy 1 scoring card", "×4", "49335d"),
        _ => null
    };

    public static bool HasBattlePenalty(this Artifact item) => item is Artifact.GlassCannon or Artifact.Greed
        or Artifact.Overload or Artifact.LastResort or Artifact.CursedCrown;
}

public partial class ScoreChallenge
{
    // Selling removes the benefit now. Keep resource penalties until the battle ends.
    [JsonInclude] internal HashSet<Artifact> SoldPenalties { get; private set; } = new();
    private int Penalty(Artifact item, int amount) =>
        Artifacts.Contains(item) || SoldPenalties.Contains(item) ? amount : 0;

    [JsonIgnore] public int PactCost => Coins >= 2 && Artifacts.Contains(Artifact.BloodPact) ? 2 : 0;
    private int ConstellationLevels => Artifacts.Contains(Artifact.ForbiddenKnowledge) ? 2 : 1;

    public string ConsumableDescription(Consumable item) => item.IsSpell() || ConstellationLevels == 1
        ? item.Info().Description
        : $"{item.Combination()} +2 levels\n+{2 * BonusPerLevel} bonus, +{2 * MultiplierPerLevel} multiplier";

    private ScorePreview ApplyRisk(Artifact item, ScorePreview score, int playsRemaining)
    {
        decimal multiplier = score.Multiplier;
        return score with { Multiplier = item switch
        {
            Artifact.GlassCannon => multiplier * 3,
            Artifact.LastResort when playsRemaining == 1 => multiplier * 5,
            Artifact.BloodPact when PactCost > 0 => multiplier + 50,
            Artifact.CursedCrown => multiplier * 2.5m,
            Artifact.SoulEater => multiplier * 4,
            _ => multiplier
        }};
    }
}
