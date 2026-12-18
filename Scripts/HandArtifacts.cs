using System.Collections.Generic;

public record HandBonus(string Name, string Combination, string Symbol, string Color,
    int Price, int Points, int Mult)
{
    public string Amount => Points > 0 ? $"+{Points} pts" : $"+{Mult} Mult";
    public ArtifactInfo Info => new(Name, Price, Combination == "High Card"
        ? $"{Amount} on any hand" : $"{Amount} if hand contains {Combination}", Symbol, Color);

    public ScorePreview Apply(ScorePreview score, IReadOnlySet<string> patterns) =>
        !patterns.Contains(Combination) ? score : score with
        {
            HandBonus = score.HandBonus + Points,
            Multiplier = score.Multiplier + Mult
        };
}

public static class HandArtifacts
{
    private static readonly Dictionary<Artifact, HandBonus> Bonuses = Build();
    public static HandBonus HandEffect(this Artifact item) => Bonuses.GetValueOrDefault(item);

    private static Dictionary<Artifact, HandBonus> Build()
    {
        var bonuses = new Dictionary<Artifact, HandBonus>();
        string[] versions = ["I", "II", "III"];
        int[] prices = [5, 7, 9];
        void Group(string hand, string symbol, string color,
            string multName, Artifact[] mult, string pointsName, Artifact[] points)
        {
            for (int i = 0; i < versions.Length; i++)
            {
                bonuses.Add(mult[i], new($"{multName} {versions[i]}", hand, symbol, color,
                    prices[i], 0, 4 * (i + 1)));
                bonuses.Add(points[i], new($"{pointsName} {versions[i]}", hand, symbol, color,
                    prices[i], 40 * (i + 1), 0));
            }
        }

        Group("High Card", "High", "475579",
            "Peak", [Artifact.PeakI, Artifact.PeakII, Artifact.PeakIII],
            "Solo", [Artifact.SoloI, Artifact.SoloII, Artifact.SoloIII]);
        Group("Pair", "Pair", "245c77",
            "Bond", [Artifact.BondI, Artifact.BondII, Artifact.BondIII],
            "Twin", [Artifact.TwinI, Artifact.TwinII, Artifact.TwinIII]);
        Group("Two Pair", "2 Pair", "18605d",
            "Duo", [Artifact.DuoI, Artifact.DuoII, Artifact.DuoIII],
            "Link", [Artifact.LinkI, Artifact.LinkII, Artifact.LinkIII]);
        Group("Three of a Kind", "Trio", "76508c",
            "Triad", [Artifact.TriadI, Artifact.TriadII, Artifact.TriadIII],
            "Trine", [Artifact.TrineI, Artifact.TrineII, Artifact.TrineIII]);
        Group("Straight", "Run", "824630",
            "Trail", [Artifact.TrailI, Artifact.TrailII, Artifact.TrailIII],
            "Path", [Artifact.PathI, Artifact.PathII, Artifact.PathIII]);
        Group("Flush", "Flush", "275b96",
            "Wave", [Artifact.WaveI, Artifact.WaveII, Artifact.WaveIII],
            "Mist", [Artifact.MistI, Artifact.MistII, Artifact.MistIII]);
        Group("Full House", "Full", "963759",
            "Keep", [Artifact.KeepI, Artifact.KeepII, Artifact.KeepIII],
            "Hall", [Artifact.HallI, Artifact.HallII, Artifact.HallIII]);
        Group("Four of a Kind", "Quad", "73392a",
            "Fort", [Artifact.FortI, Artifact.FortII, Artifact.FortIII],
            "Wall", [Artifact.WallI, Artifact.WallII, Artifact.WallIII]);
        Group("Straight Flush", "S.F.", "266963",
            "Storm", [Artifact.StormI, Artifact.StormII, Artifact.StormIII],
            "Gale", [Artifact.GaleI, Artifact.GaleII, Artifact.GaleIII]);
        Group("Royal Flush", "Royal", "936121",
            "Regal", [Artifact.RegalI, Artifact.RegalII, Artifact.RegalIII],
            "Throne", [Artifact.ThroneI, Artifact.ThroneII, Artifact.ThroneIII]);
        return bonuses;
    }
}
