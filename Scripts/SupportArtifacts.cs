using System.Linq;
using System.Text.Json.Serialization;

public record SupportBonus(string Name, int Price, string Effect, string Symbol, string Color,
    int Plays = 0, int Discards = 0, int Cards = 0)
{
    public ArtifactInfo Info => new(Name, Price, Effect, Symbol, Color);
}

public static class SupportArtifacts
{
    public static SupportBonus SupportEffect(this Artifact item) => item switch
    {
        Artifact.EnduranceI => new("Endurance I", 5, "+1 play", "▶", "245779", Plays: 1),
        Artifact.EnduranceII => new("Endurance II", 7, "+2 plays", "▶", "245779", Plays: 2),
        Artifact.EnduranceIII => new("Endurance III", 9, "+3 plays", "▶", "245779", Plays: 3),
        Artifact.RenewalI => new("Renewal I", 5, "+1 discard", "↻", "87374b", Discards: 1),
        Artifact.RenewalII => new("Renewal II", 7, "+2 discards", "↻", "87374b", Discards: 2),
        Artifact.RenewalIII => new("Renewal III", 9, "+3 discards", "↻", "87374b", Discards: 3),
        Artifact.ExpansionI => new("Expansion I", 5, "+1 hand size", "+", "286557", Cards: 1),
        Artifact.ExpansionII => new("Expansion II", 7, "+2 hand size", "+", "286557", Cards: 2),
        Artifact.ExpansionIII => new("Expansion III", 9, "+3 hand size", "+", "286557", Cards: 3),
        _ => null
    };
}

public partial class ScoreChallenge
{
    // Save permanent upgrades separately so loading never applies an Artifact twice.
    [JsonIgnore] public int PlayLimit => MaxPlays + Artifacts.Sum(a => a.SupportEffect()?.Plays ?? 0);
    [JsonIgnore] public int DiscardLimit => MaxDiscards + Artifacts.Sum(a => a.SupportEffect()?.Discards ?? 0);
    [JsonIgnore] public int HandLimit => HandSize + Artifacts.Sum(a => a.SupportEffect()?.Cards ?? 0);
}
