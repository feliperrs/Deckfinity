using System.Collections.Generic;

public record RankBonus(string Name, string Symbol, string Color, int Price, int Points, int Mult,
    string Description, Rank[] Ranks) : ScoringBonus(Name, Symbol, Color, Price, Points, Mult)
{
    protected override string Target => Description;
    protected override bool Matches(Card card, HandRules rules) =>
        Ranks is [Rank.Jack, Rank.Queen, Rank.King] ? rules.IsFace(card) :
            System.Array.IndexOf(Ranks, card.Rank) >= 0;
}

public static class RankArtifacts
{
    public static readonly IReadOnlyDictionary<Artifact, RankBonus> Bonuses = Build();

    private static Dictionary<Artifact, RankBonus> Build()
    {
        var bonuses = new Dictionary<Artifact, RankBonus>();
        void Group(string symbol, string description, Rank[] ranks, string color,
            string multName, Artifact[] mult, string pointsName, Artifact[] points)
        {
            string[] versions = ["I", "II", "III"];
            int[] prices = [5, 7, 9];
            int[] multipliers = [2, 3, 4];
            int[] values = [20, 35, 50];
            for (int i = 0; i < versions.Length; i++)
            {
                bonuses.Add(mult[i], new($"{multName} {versions[i]}", symbol, color, prices[i],
                    0, multipliers[i], description, ranks));
                bonuses.Add(points[i], new($"{pointsName} {versions[i]}", symbol, color, prices[i],
                    values[i], 0, description, ranks));
            }
        }

        Group("A", "Ace", [Rank.Ace], "865525",
            "Halo", [Artifact.HaloI, Artifact.HaloII, Artifact.HaloIII],
            "Opal", [Artifact.OpalI, Artifact.OpalII, Artifact.OpalIII]);
        Group("J Q K", "face card (J, Q, K)", [Rank.Jack, Rank.Queen, Rank.King], "743870",
            "Reign", [Artifact.ReignI, Artifact.ReignII, Artifact.ReignIII],
            "Ivory", [Artifact.IvoryI, Artifact.IvoryII, Artifact.IvoryIII]);
        Group("Even", "even card (2, 4, 6, 8, 10)", [Rank.Two, Rank.Four, Rank.Six, Rank.Eight, Rank.Ten], "205677",
            "Sync", [Artifact.SyncI, Artifact.SyncII, Artifact.SyncIII],
            "Pearl", [Artifact.PearlI, Artifact.PearlII, Artifact.PearlIII]);
        Group("Odd", "odd card (3, 5, 7, 9)", [Rank.Three, Rank.Five, Rank.Seven, Rank.Nine], "904038",
            "Chaos", [Artifact.ChaosI, Artifact.ChaosII, Artifact.ChaosIII],
            "Amber", [Artifact.AmberI, Artifact.AmberII, Artifact.AmberIII]);
        Group("Prime", "prime card (2, 3, 5, 7)", [Rank.Two, Rank.Three, Rank.Five, Rank.Seven], "17685d",
            "Nova", [Artifact.NovaI, Artifact.NovaII, Artifact.NovaIII],
            "Flint", [Artifact.FlintI, Artifact.FlintII, Artifact.FlintIII]);
        return bonuses;
    }
}
