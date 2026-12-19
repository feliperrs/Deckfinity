using System.Collections.Generic;

public record HandBonus(string Name, string Combination, string Symbol, string Color,
    int Price, int Points, int Mult, decimal Factor = 1m)
{
    public string Amount => Factor != 1m ? System.FormattableString.Invariant($"×{Factor} Mult")
        : Points > 0 ? $"+{Points} pts" : $"+{Mult} Mult";
    public ArtifactInfo Info => new(Name, Price, Combination == "High Card"
        ? $"{Amount} on any hand" : $"{Amount} if hand contains {Combination}", Symbol, Color);

    public ScorePreview Apply(ScorePreview score, IReadOnlySet<string> patterns) =>
        !patterns.Contains(Combination) ? score : score with
        {
            HandBonus = score.HandBonus + Points,
            Multiplier = (score.Multiplier + Mult) * Factor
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
            string multName, Artifact[] mult, string pointsName, Artifact[] points,
            string factorName, Artifact[] multipliers, int startingPrice, decimal[] factors)
        {
            for (int i = 0; i < versions.Length; i++)
            {
                bonuses.Add(mult[i], new($"{multName} {versions[i]}", hand, symbol, color,
                    prices[i], 0, 4 * (i + 1)));
                bonuses.Add(points[i], new($"{pointsName} {versions[i]}", hand, symbol, color,
                    prices[i], 40 * (i + 1), 0));
                bonuses.Add(multipliers[i], new($"{factorName} {versions[i]}", hand, symbol, color,
                    startingPrice + 2 * i, 0, 0, factors[i]));
            }
        }

        Group("High Card", "High", "475579",
            "Peak", [Artifact.PeakI, Artifact.PeakII, Artifact.PeakIII],
            "Solo", [Artifact.SoloI, Artifact.SoloII, Artifact.SoloIII],
            "Apex", [Artifact.ApexI, Artifact.ApexII, Artifact.ApexIII],
            5, [1.1m, 1.2m, 1.3m]);
        Group("Pair", "Pair", "245c77",
            "Bond", [Artifact.BondI, Artifact.BondII, Artifact.BondIII],
            "Twin", [Artifact.TwinI, Artifact.TwinII, Artifact.TwinIII],
            "Oath", [Artifact.OathI, Artifact.OathII, Artifact.OathIII],
            5, [1.2m, 1.4m, 1.6m]);
        Group("Two Pair", "2 Pair", "18605d",
            "Duo", [Artifact.DuoI, Artifact.DuoII, Artifact.DuoIII],
            "Link", [Artifact.LinkI, Artifact.LinkII, Artifact.LinkIII],
            "Weave", [Artifact.WeaveI, Artifact.WeaveII, Artifact.WeaveIII],
            5, [1.3m, 1.6m, 2m]);
        Group("Three of a Kind", "Trio", "76508c",
            "Triad", [Artifact.TriadI, Artifact.TriadII, Artifact.TriadIII],
            "Trine", [Artifact.TrineI, Artifact.TrineII, Artifact.TrineIII],
            "Spire", [Artifact.SpireI, Artifact.SpireII, Artifact.SpireIII],
            5, [1.4m, 1.8m, 2.2m]);
        Group("Straight", "Run", "824630",
            "Trail", [Artifact.TrailI, Artifact.TrailII, Artifact.TrailIII],
            "Path", [Artifact.PathI, Artifact.PathII, Artifact.PathIII],
            "Stride", [Artifact.StrideI, Artifact.StrideII, Artifact.StrideIII],
            6, [1.5m, 2m, 2.5m]);
        Group("Flush", "Flush", "275b96",
            "Wave", [Artifact.WaveI, Artifact.WaveII, Artifact.WaveIII],
            "Mist", [Artifact.MistI, Artifact.MistII, Artifact.MistIII],
            "Surge", [Artifact.SurgeI, Artifact.SurgeII, Artifact.SurgeIII],
            6, [1.5m, 2m, 2.5m]);
        Group("Full House", "Full", "963759",
            "Keep", [Artifact.KeepI, Artifact.KeepII, Artifact.KeepIII],
            "Hall", [Artifact.HallI, Artifact.HallII, Artifact.HallIII],
            "Vault", [Artifact.VaultI, Artifact.VaultII, Artifact.VaultIII],
            6, [1.75m, 2.25m, 3m]);
        Group("Four of a Kind", "Quad", "73392a",
            "Fort", [Artifact.FortI, Artifact.FortII, Artifact.FortIII],
            "Wall", [Artifact.WallI, Artifact.WallII, Artifact.WallIII],
            "Bastion", [Artifact.BastionI, Artifact.BastionII, Artifact.BastionIII],
            7, [2m, 2.5m, 3.5m]);
        Group("Straight Flush", "S.F.", "266963",
            "Storm", [Artifact.StormI, Artifact.StormII, Artifact.StormIII],
            "Gale", [Artifact.GaleI, Artifact.GaleII, Artifact.GaleIII],
            "Tempest", [Artifact.TempestI, Artifact.TempestII, Artifact.TempestIII],
            7, [2.5m, 3m, 4m]);
        Group("Royal Flush", "Royal", "936121",
            "Regal", [Artifact.RegalI, Artifact.RegalII, Artifact.RegalIII],
            "Throne", [Artifact.ThroneI, Artifact.ThroneII, Artifact.ThroneIII],
            "Empire", [Artifact.EmpireI, Artifact.EmpireII, Artifact.EmpireIII],
            8, [3m, 4m, 5m]);
        return bonuses;
    }
}
