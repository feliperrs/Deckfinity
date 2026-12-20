using System.Collections.Generic;

public enum Artifact
{
    // Append new IDs to keep existing saves compatible.
    Ember, Mirror, Prism, Thorn, Crest, Tide, Crown, Echo, Bolt, Lens,
    PulseI, PulseII, PulseIII, RubyI, RubyII, RubyIII,
    FlareI, FlareII, FlareIII, TopazI, TopazII, TopazIII,
    BloomI, BloomII, BloomIII, JadeI, JadeII, JadeIII,
    ShadeI, ShadeII, ShadeIII, OnyxI, OnyxII, OnyxIII,
    HaloI, HaloII, HaloIII, OpalI, OpalII, OpalIII,
    ReignI, ReignII, ReignIII, IvoryI, IvoryII, IvoryIII,
    SyncI, SyncII, SyncIII, PearlI, PearlII, PearlIII,
    ChaosI, ChaosII, ChaosIII, AmberI, AmberII, AmberIII,
    NovaI, NovaII, NovaIII, FlintI, FlintII, FlintIII,
    PeakI, PeakII, PeakIII, SoloI, SoloII, SoloIII,
    BondI, BondII, BondIII, TwinI, TwinII, TwinIII,
    DuoI, DuoII, DuoIII, LinkI, LinkII, LinkIII,
    TriadI, TriadII, TriadIII, TrineI, TrineII, TrineIII,
    TrailI, TrailII, TrailIII, PathI, PathII, PathIII,
    WaveI, WaveII, WaveIII, MistI, MistII, MistIII,
    KeepI, KeepII, KeepIII, HallI, HallII, HallIII,
    FortI, FortII, FortIII, WallI, WallII, WallIII,
    StormI, StormII, StormIII, GaleI, GaleII, GaleIII,
    RegalI, RegalII, RegalIII, ThroneI, ThroneII, ThroneIII,
    TreasureChestI, TreasureChestII, TreasureChestIII,
    MerchantI, MerchantII, MerchantIII,
    RecyclerI, RecyclerII, RecyclerIII,
    BankerI, BankerII, BankerIII,
    ProspectorI, ProspectorII, ProspectorIII,
    ScavengerI, ScavengerII, ScavengerIII,
    InvestorI, InvestorII, InvestorIII,
    GamblerI, GamblerII, GamblerIII,
    EnduranceI, EnduranceII, EnduranceIII,
    RenewalI, RenewalII, RenewalIII,
    ExpansionI, ExpansionII, ExpansionIII,
    AmplifierI, AmplifierII, AmplifierIII,
    InfernoI, InfernoII, InfernoIII,
    RadianceI, RadianceII, RadianceIII,
    OvergrowthI, OvergrowthII, OvergrowthIII,
    EclipseI, EclipseII, EclipseIII,
    ApexI, ApexII, ApexIII,
    OathI, OathII, OathIII,
    WeaveI, WeaveII, WeaveIII,
    SpireI, SpireII, SpireIII,
    StrideI, StrideII, StrideIII,
    SurgeI, SurgeII, SurgeIII,
    VaultI, VaultII, VaultIII,
    BastionI, BastionII, BastionIII,
    TempestI, TempestII, TempestIII,
    EmpireI, EmpireII, EmpireIII,
    Bloodlust, Scholar, Hoarder, Executioner, DivineFavor, Survivor,
    GlassCannon, Greed, Overload, LastResort, BloodPact, CursedCrown, ForbiddenKnowledge, SoulEater,
    Chromatic, Shortcut, Leapfrog, Duality, RoyalBlood, Wildcard, Infinity, Chameleon,
    Encore, Finale, RoyalEncore, LowTide, HighTide, Resonance, RunicPulse, ArcanePulse, Solitude, Repetition,
    Brotherhood, Collective, Harmony, LoneWolf, Conduit, EssenceCollector, DivineConnection,
    Mimic, Reflection, Mastermind, Doppelganger,
    FirstStrike, Finisher, Desperation, Patience, Precision, FullForce, Momentum, Adaptation, Relentless, Underdog,
    Recycling, Fuel, Sacrifice, Focus, RoyalTribute, AceOffering, SecondChance, Fortune, Accumulation, Rebirth,
    Minimalist, Arsenal, RoyalCourt, AceDynasty, Numerology, Runesmith, Enchanter, EssenceMaster, Dominion, Purity,
    Spellbook, ArcaneMastery, ManaSurge, MagicMerchant, Stargazer, CosmicPower, Supernova,
    DarkGrimoire, ForbiddenTreasure, DarkProtection,
    Blacksmith, Arcanist, MidasTouch, FortuneWeaver, Runemaster, MysticForge, Ascendant, Evolution, Replicator, Purifier,
    PhoenixHeart, HourglassOfEternity, PhilosophersStone, ChaosOrb, InfinityCore,
}

public record SuitBonus(string Name, Suit Suit, string Symbol, string Color, int Price,
    int Points = 0, int Mult = 0, decimal Factor = 1m) : ScoringBonus(Name, Symbol, Color, Price, Points, Mult, Factor)
{
    protected override bool Matches(Card card, HandRules rules) => rules.MatchesSuit(card, Suit);
}

public abstract record ScoringBonus(string Name, string Symbol, string Color, int Price, int Points, int Mult,
    decimal Factor = 1m)
{
    protected abstract bool Matches(Card card, HandRules rules);
    protected virtual string Target => Symbol;
    public string Amount => Factor != 1m ? System.FormattableString.Invariant($"×{Factor} Mult")
        : Points > 0 ? $"+{Points} pts" : $"+{Mult} Mult";
    public ArtifactInfo Info => new(Name, Price, $"{Amount} per scoring {Target}", Symbol, Color);

    public ScorePreview Apply(ScorePreview score, IEnumerable<Card> scoringCards, HandRules rules = default,
        ActivationPlan plan = null)
    {
        int triggers = 0;
        foreach (var card in scoringCards)
            if (Matches(card, rules)) triggers += plan?.Count(card) ?? card.ScoringActivations;
        decimal multiplier = score.Multiplier + Mult * triggers;
        if (Factor != 1m)
            for (int i = 0; i < triggers; i++)
                multiplier *= Factor;
        return score with
        {
            CardPoints = ScoreMath.Add(score.CardPoints, Points * triggers),
            Multiplier = multiplier
        };
    }
}

public record ArtifactInfo(string Name, int Price, string Effect, string Symbol, string Color)
{
    public int Resale => System.Math.Max(1, Price / 2);
}

public static class ArtifactCatalog
{
    public const int Capacity = 5;

    private static readonly Dictionary<Artifact, SuitBonus> SuitBonuses = new()
    {
        [Artifact.PulseI] = new("Pulse I", Suit.Hearts, "♥", "95354e", 5, Mult: 2),
        [Artifact.PulseII] = new("Pulse II", Suit.Hearts, "♥", "95354e", 7, Mult: 3),
        [Artifact.PulseIII] = new("Pulse III", Suit.Hearts, "♥", "95354e", 9, Mult: 4),
        [Artifact.RubyI] = new("Ruby I", Suit.Hearts, "♥", "70283e", 5, Points: 20),
        [Artifact.RubyII] = new("Ruby II", Suit.Hearts, "♥", "70283e", 7, Points: 35),
        [Artifact.RubyIII] = new("Ruby III", Suit.Hearts, "♥", "70283e", 9, Points: 50),
        [Artifact.FlareI] = new("Flare I", Suit.Diamonds, "♦", "a44e19", 5, Mult: 2),
        [Artifact.FlareII] = new("Flare II", Suit.Diamonds, "♦", "a44e19", 7, Mult: 3),
        [Artifact.FlareIII] = new("Flare III", Suit.Diamonds, "♦", "a44e19", 9, Mult: 4),
        [Artifact.TopazI] = new("Topaz I", Suit.Diamonds, "♦", "793912", 5, Points: 20),
        [Artifact.TopazII] = new("Topaz II", Suit.Diamonds, "♦", "793912", 7, Points: 35),
        [Artifact.TopazIII] = new("Topaz III", Suit.Diamonds, "♦", "793912", 9, Points: 50),
        [Artifact.BloomI] = new("Bloom I", Suit.Clubs, "♣", "147254", 5, Mult: 2),
        [Artifact.BloomII] = new("Bloom II", Suit.Clubs, "♣", "147254", 7, Mult: 3),
        [Artifact.BloomIII] = new("Bloom III", Suit.Clubs, "♣", "147254", 9, Mult: 4),
        [Artifact.JadeI] = new("Jade I", Suit.Clubs, "♣", "11513f", 5, Points: 20),
        [Artifact.JadeII] = new("Jade II", Suit.Clubs, "♣", "11513f", 7, Points: 35),
        [Artifact.JadeIII] = new("Jade III", Suit.Clubs, "♣", "11513f", 9, Points: 50),
        [Artifact.ShadeI] = new("Shade I", Suit.Spades, "♠", "515394", 5, Mult: 2),
        [Artifact.ShadeII] = new("Shade II", Suit.Spades, "♠", "515394", 7, Mult: 3),
        [Artifact.ShadeIII] = new("Shade III", Suit.Spades, "♠", "515394", 9, Mult: 4),
        [Artifact.OnyxI] = new("Onyx I", Suit.Spades, "♠", "343760", 5, Points: 20),
        [Artifact.OnyxII] = new("Onyx II", Suit.Spades, "♠", "343760", 7, Points: 35),
        [Artifact.OnyxIII] = new("Onyx III", Suit.Spades, "♠", "343760", 9, Points: 50),
        [Artifact.InfernoI] = new("Inferno I", Suit.Hearts, "♥", "923450", 5, Factor: 1.1m),
        [Artifact.InfernoII] = new("Inferno II", Suit.Hearts, "♥", "923450", 7, Factor: 1.2m),
        [Artifact.InfernoIII] = new("Inferno III", Suit.Hearts, "♥", "923450", 9, Factor: 1.3m),
        [Artifact.RadianceI] = new("Radiance I", Suit.Diamonds, "♦", "98541e", 5, Factor: 1.1m),
        [Artifact.RadianceII] = new("Radiance II", Suit.Diamonds, "♦", "98541e", 7, Factor: 1.2m),
        [Artifact.RadianceIII] = new("Radiance III", Suit.Diamonds, "♦", "98541e", 9, Factor: 1.3m),
        [Artifact.OvergrowthI] = new("Overgrowth I", Suit.Clubs, "♣", "156348", 5, Factor: 1.1m),
        [Artifact.OvergrowthII] = new("Overgrowth II", Suit.Clubs, "♣", "156348", 7, Factor: 1.2m),
        [Artifact.OvergrowthIII] = new("Overgrowth III", Suit.Clubs, "♣", "156348", 9, Factor: 1.3m),
        [Artifact.EclipseI] = new("Eclipse I", Suit.Spades, "♠", "443672", 5, Factor: 1.1m),
        [Artifact.EclipseII] = new("Eclipse II", Suit.Spades, "♠", "443672", 7, Factor: 1.2m),
        [Artifact.EclipseIII] = new("Eclipse III", Suit.Spades, "♠", "443672", 9, Factor: 1.3m),
    };

    public static SuitBonus SuitEffect(this Artifact item) => SuitBonuses.GetValueOrDefault(item);

    public static ScoringBonus ScoringEffect(this Artifact item) =>
        (ScoringBonus)item.SuitEffect() ?? RankArtifacts.Bonuses.GetValueOrDefault(item);

    public static bool UsesCompactTitle(this Artifact item) =>
        item.EconomyEffect() != null || item.SupportEffect() != null || item.AmplifierFactor() > 1m ||
        item.SuitEffect()?.Factor > 1m || item.EvolutionInfo() != null || item.RiskInfo() != null ||
        item.RuleInfo() != null || item.RetriggerInfo() != null || item.SynergyInfo() != null ||
        item.CopyInfo() != null || item.ConditionalInfo() != null || item.DiscardInfo() != null ||
        item.CompositionInfo() != null || item.MagicArtifactInfo() != null || item.TransformationInfo() != null ||
        item is Artifact.PhoenixHeart or Artifact.HourglassOfEternity or Artifact.PhilosophersStone or Artifact.ChaosOrb
            or Artifact.InfinityCore;

    public static decimal AmplifierFactor(this Artifact item) => item switch
    {
        Artifact.AmplifierI => 1.25m,
        Artifact.AmplifierII => 1.5m,
        Artifact.AmplifierIII => 2m,
        _ => 1m
    };

    private static ArtifactInfo AmplifierInfo(Artifact item, string tier, int price) =>
        new($"Amplifier {tier}", price, System.FormattableString.Invariant($"×{item.AmplifierFactor()} Mult"),
            "×", "50368a");

    public static ArtifactInfo Info(this Artifact item) => item switch
    {
        Artifact.PhoenixHeart => new("Phoenix Heart", 15, "Win on defeat if enemy HP is 50% or less. Consumed on use.", "♥", "a63d36"),
        Artifact.HourglassOfEternity => new("Hourglass of Eternity", 15, "Out of plays? Convert each remaining discard into 1 play.", "1:1", "85511d"),
        Artifact.PhilosophersStone => new("Philosopher's Stone", 15, "Starts at ×1 Mult. Add 0.25 per 5 coins held.", "◆", "85511d"),
        Artifact.ChaosOrb => new("Chaos Orb", 15, "Random ×0.5 to ×10 Mult per play", "?", "69388c"),
        Artifact.InfinityCore => new("Infinity Core", 20, "Shuffle played and discarded cards back whenever the deck runs out.", "∞", "51448b"),
        Artifact.AmplifierI => AmplifierInfo(item, "I", 6),
        Artifact.AmplifierII => AmplifierInfo(item, "II", 8),
        Artifact.AmplifierIII => AmplifierInfo(item, "III", 10),
        Artifact.Ember => new("Ember", 5, "+5 hand bonus", "✦", "923d3b"),
        Artifact.Mirror => new("Mirror", 7, "Double hand bonus", "◇", "285a91"),
        Artifact.Prism => new("Prism", 8, "+1 multiplier", "△", "654292"),
        Artifact.Thorn => new("Thorn", 4, "Pair: +15 hand bonus", "♠", "126053"),
        Artifact.Crest => new("Crest", 4, "Any hand: +10 bonus", "♜", "824833"),
        Artifact.Tide => new("Tide", 6, "Flush: +2 multiplier", "≈", "17617b"),
        Artifact.Crown => new("Crown", 6, "Full House: +3 multiplier", "♛", "674a23"),
        Artifact.Echo => new("Echo", 5, "Two Pair: +20 bonus", "◈", "793c68"),
        Artifact.Bolt => new("Bolt", 5, "Straight: +2 multiplier", "ϟ", "455399"),
        Artifact.Lens => new("Lens", 5, "Three of a Kind: +20 bonus", "◎", "30647a"),
        _ => item.ScoringEffect()?.Info ?? item.HandEffect()?.Info ?? item.EconomyEffect()?.Info
            ?? item.SupportEffect()?.Info ?? item.EvolutionInfo() ?? item.RiskInfo()
            ?? item.RuleInfo() ?? item.RetriggerInfo() ?? item.SynergyInfo() ?? item.CopyInfo()
            ?? item.ConditionalInfo() ?? item.DiscardInfo() ?? item.CompositionInfo()
            ?? item.MagicArtifactInfo() ?? item.TransformationInfo()
            ?? throw new System.ArgumentOutOfRangeException(nameof(item))
    };

    public static ScorePreview Apply(this Artifact item, ScorePreview score, IEnumerable<Card> scoringCards,
        IReadOnlySet<string> patterns, HandRules rules = default, ActivationPlan plan = null) => item switch
    {
        Artifact.AmplifierI or Artifact.AmplifierII or Artifact.AmplifierIII =>
            score with { Multiplier = score.Multiplier * item.AmplifierFactor() },
        Artifact.Ember => score with { HandBonus = score.HandBonus + 5 },
        Artifact.Mirror => score with { HandBonus = score.HandBonus * 2 },
        Artifact.Prism => score with { Multiplier = score.Multiplier + 1 },
        Artifact.Thorn when patterns.Contains("Pair") => score with { HandBonus = score.HandBonus + 15 },
        Artifact.Crest when patterns.Contains("High Card") => score with { HandBonus = score.HandBonus + 10 },
        Artifact.Tide when patterns.Contains("Flush") => score with { Multiplier = score.Multiplier + 2 },
        Artifact.Crown when patterns.Contains("Full House") => score with { Multiplier = score.Multiplier + 3 },
        Artifact.Echo when patterns.Contains("Two Pair") => score with { HandBonus = score.HandBonus + 20 },
        Artifact.Bolt when patterns.Contains("Straight") => score with { Multiplier = score.Multiplier + 2 },
        Artifact.Lens when patterns.Contains("Three of a Kind") => score with { HandBonus = score.HandBonus + 20 },
        _ => item.ScoringEffect()?.Apply(score, scoringCards, rules, plan) ?? item.HandEffect()?.Apply(score, patterns) ?? score
    };
}
