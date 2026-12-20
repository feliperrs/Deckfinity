using System;
using System.Text.Json.Serialization;

public enum DeckSkillBranch { Power, Endurance, Mastery, Fortune, Progression }

public readonly record struct DeckSkillRanks(int Power = 0, int Endurance = 0, int Mastery = 0,
    int Fortune = 0, int Progression = 0)
{
    public int Rank(DeckSkillBranch branch) => branch switch
    {
        DeckSkillBranch.Power => Power,
        DeckSkillBranch.Endurance => Endurance,
        DeckSkillBranch.Mastery => Mastery,
        DeckSkillBranch.Fortune => Fortune,
        DeckSkillBranch.Progression => Progression,
        _ => throw new ArgumentOutOfRangeException(nameof(branch))
    };

    public DeckSkillRanks WithRank(DeckSkillBranch branch, int rank) => branch switch
    {
        DeckSkillBranch.Power => this with { Power = rank },
        DeckSkillBranch.Endurance => this with { Endurance = rank },
        DeckSkillBranch.Mastery => this with { Mastery = rank },
        DeckSkillBranch.Fortune => this with { Fortune = rank },
        DeckSkillBranch.Progression => this with { Progression = rank },
        _ => throw new ArgumentOutOfRangeException(nameof(branch))
    };

    [JsonIgnore] public int Spent => CostThrough(Power) + CostThrough(Endurance) + CostThrough(Mastery) +
        CostThrough(Fortune) + CostThrough(Progression);

    private static int CostThrough(int rank) => rank * (rank + 1) / 2;

    public bool IsValid() => Power is >= 0 and <= 5 && Endurance is >= 0 and <= 5 && Mastery is >= 0 and <= 5 &&
        Fortune is >= 0 and <= 5 && Progression is >= 0 and <= 5;
}

public static class DeckSkillTree
{
    public const int MaxRank = 5;
    public const int ResetPrice = 5;

    private static readonly string[][] Effects =
    {
        new[] { "+5 Card Points", "+10 Hand Bonus", "+0.25 Mult", "+5% damage", "+10% damage" },
        new[] { "+3% resistance", "+5% resistance", "+1 hand size", "+1 play", "+1 play" },
        new[] { "+1 discard", "+5 Card Points after discard", "+1 discard", "+1 hand size", "+10% damage after discard" },
        new[] { "+1 coin per victory", "+1 coin per elite", "+2 coins per boss", "-1 reroll cost", "+10% victory coins" },
        new[] { "+5% deck XP", "+5% equipment XP", "+5% stone XP", "+10% deck XP", "+15% deck XP" }
    };

    public static string Effect(DeckSkillBranch branch, int rank) => Effects[(int)branch][rank - 1];

    public static int NextCost(DeckProgress deck, DeckSkillBranch branch) => deck.Skills.Rank(branch) + 1;

    public static bool CanLearn(DeckProgress deck, DeckSkillBranch branch) => deck != null && deck.IsValid() &&
        Enum.IsDefined(branch) && NextCost(deck, branch) <= MaxRank && deck.AvailableSkillPoints >= NextCost(deck, branch);

    public static int CardPoints(DeckSkillRanks ranks, bool discarded) => (ranks.Power >= 1 ? 5 : 0) +
        (ranks.Mastery >= 2 && discarded ? 5 : 0);
    public static int HandBonus(DeckSkillRanks ranks) => ranks.Power >= 2 ? 10 : 0;
    public static decimal Multiplier(DeckSkillRanks ranks) => ranks.Power >= 3 ? 0.25m : 0;
    public static decimal DamageBonus(DeckSkillRanks ranks, bool discarded) => (ranks.Power >= 4 ? 0.05m : 0) +
        (ranks.Power >= 5 ? 0.10m : 0) + (ranks.Mastery >= 5 && discarded ? 0.10m : 0);
    public static decimal Resistance(DeckSkillRanks ranks) => (ranks.Endurance >= 1 ? 0.03m : 0) +
        (ranks.Endurance >= 2 ? 0.05m : 0);
    public static int Plays(DeckSkillRanks ranks) => (ranks.Endurance >= 4 ? 1 : 0) + (ranks.Endurance >= 5 ? 1 : 0);
    public static int Discards(DeckSkillRanks ranks) => (ranks.Mastery >= 1 ? 1 : 0) + (ranks.Mastery >= 3 ? 1 : 0);
    public static int HandSize(DeckSkillRanks ranks) => (ranks.Endurance >= 3 ? 1 : 0) + (ranks.Mastery >= 4 ? 1 : 0);

    public static int VictoryCoins(DeckSkillRanks ranks, string category) => (ranks.Fortune >= 1 ? 1 : 0) +
        (ranks.Fortune >= 2 && category == "Elite" ? 1 : 0) + (ranks.Fortune >= 3 && category == "Boss" ? 2 : 0);
    public static int RerollDiscount(DeckSkillRanks ranks) => ranks.Fortune >= 4 ? 1 : 0;
    public static int VictoryCoinBonus(DeckSkillRanks ranks, int subtotal) => ranks.Fortune >= 5 ? (int)(((long)subtotal + 5) / 10) : 0;

    public static int DeckExperience(DeckSkillRanks ranks, int experience) => BonusExperience(experience,
        (ranks.Progression >= 1 ? 5 : 0) + (ranks.Progression >= 4 ? 10 : 0) + (ranks.Progression >= 5 ? 15 : 0));
    public static int EquipmentExperience(DeckSkillRanks ranks, int experience) => BonusExperience(experience, ranks.Progression >= 2 ? 5 : 0);
    public static int StoneExperience(DeckSkillRanks ranks, int experience) => BonusExperience(experience, ranks.Progression >= 3 ? 5 : 0);

    private static int BonusExperience(int experience, int percent) => ScoreMath.ClampCoins(((long)experience * (100 + percent) + 50) / 100);
}
