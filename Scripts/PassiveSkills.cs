using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Serialization;

public enum PassiveSkillBranch { Power, Endurance, Mastery, Fortune, Progression }

public readonly record struct PassiveSkillRanks(int Power = 0, int Endurance = 0, int Mastery = 0, int Fortune = 0, int Progression = 0)
{
    public int Rank(PassiveSkillBranch branch) => branch switch
    {
        PassiveSkillBranch.Power => Power,
        PassiveSkillBranch.Endurance => Endurance,
        PassiveSkillBranch.Mastery => Mastery,
        PassiveSkillBranch.Fortune => Fortune,
        PassiveSkillBranch.Progression => Progression,
        _ => throw new ArgumentOutOfRangeException(nameof(branch))
    };

    public PassiveSkillRanks WithRank(PassiveSkillBranch branch, int rank) => branch switch
    {
        PassiveSkillBranch.Power => this with { Power = rank },
        PassiveSkillBranch.Endurance => this with { Endurance = rank },
        PassiveSkillBranch.Mastery => this with { Mastery = rank },
        PassiveSkillBranch.Fortune => this with { Fortune = rank },
        PassiveSkillBranch.Progression => this with { Progression = rank },
        _ => throw new ArgumentOutOfRangeException(nameof(branch))
    };

    [JsonIgnore] public int Spent => CostThrough(Power) + CostThrough(Endurance) + CostThrough(Mastery) + CostThrough(Fortune) + CostThrough(Progression);
    private static int CostThrough(int rank) => rank * (rank + 1) / 2;
    public bool IsValid() => Power is >= 0 and <= 5 && Endurance is >= 0 and <= 5 && Mastery is >= 0 and <= 5 &&
        Fortune is >= 0 and <= 5 && Progression is >= 0 and <= 5;
}

public static class PassiveSkillTree
{
    public const int MaxRank = 5;
    public const int ResetPrice = 5;
    private static readonly string[][] Effects =
    {
        new[] { "+5 Card Points", "+10 Hand Bonus", "+0.25 Mult", "+5% damage", "+10% damage" },
        new[] { "+3% resistance", "+1 discard", "+1 hand size", "+1 play", "+5% resistance" },
        new[] { "+5 Card Points after discard", "+0.25 Mult with five cards", "+5 Hand Bonus on first attack", "+5% damage after discard", "+10% damage on last play" },
        new[] { "+1 coin per victory", "+1 coin per elite", "+2 coins per boss", "-1 reroll cost", "+10% victory coins" },
        new[] { "+10% deck XP", "+10% card XP", "+10% Artifact XP", "+10% equipment XP", "+10% stone XP" }
    };

    public static string Effect(PassiveSkillBranch branch, int rank) => Effects[(int)branch][rank - 1];
    public static int CardPoints(PassiveSkillRanks ranks, BattleContext battle) => (ranks.Power >= 1 ? 5 : 0) + (ranks.Mastery >= 1 && battle.HasDiscarded ? 5 : 0);
    public static int HandBonus(PassiveSkillRanks ranks, BattleContext battle) => (ranks.Power >= 2 ? 10 : 0) + (ranks.Mastery >= 3 && battle.PreviousPlays == 0 ? 5 : 0);
    public static decimal Multiplier(PassiveSkillRanks ranks, int playedCount) => (ranks.Power >= 3 ? 0.25m : 0) + (ranks.Mastery >= 2 && playedCount == 5 ? 0.25m : 0);
    public static decimal DamageBonus(PassiveSkillRanks ranks, BattleContext battle) => (ranks.Power >= 4 ? 0.05m : 0) +
        (ranks.Power >= 5 ? 0.10m : 0) + (ranks.Mastery >= 4 && battle.HasDiscarded ? 0.05m : 0) +
        (ranks.Mastery >= 5 && battle.PlaysRemaining == 1 ? 0.10m : 0);
    public static decimal Resistance(PassiveSkillRanks ranks) => (ranks.Endurance >= 1 ? 0.03m : 0) + (ranks.Endurance >= 5 ? 0.05m : 0);
    public static int Plays(PassiveSkillRanks ranks) => ranks.Endurance >= 4 ? 1 : 0;
    public static int Discards(PassiveSkillRanks ranks) => ranks.Endurance >= 2 ? 1 : 0;
    public static int HandSize(PassiveSkillRanks ranks) => ranks.Endurance >= 3 ? 1 : 0;
    public static int VictoryCoins(PassiveSkillRanks ranks, string category) => (ranks.Fortune >= 1 ? 1 : 0) +
        (ranks.Fortune >= 2 && category == "Elite" ? 1 : 0) + (ranks.Fortune >= 3 && category == "Boss" ? 2 : 0);
    public static int RerollDiscount(PassiveSkillRanks ranks) => ranks.Fortune >= 4 ? 1 : 0;
    public static int VictoryCoinBonus(PassiveSkillRanks ranks, int subtotal) => ranks.Fortune >= 5 ? (int)(((long)subtotal + 5) / 10) : 0;
    public static int BonusExperience(PassiveSkillRanks ranks, int requiredRank, int experience) => ranks.Progression >= requiredRank
        ? ScoreMath.ClampCoins(((long)experience * 110 + 50) / 100) : experience;
}

public sealed class PlayerPassiveSkills
{
    [JsonInclude] public HashSet<Guid> EncounterClaims { get; private set; } = new();
    [JsonInclude] public PassiveSkillRanks Ranks { get; private set; }
    [JsonInclude, JsonConverter(typeof(PrestigeJsonConverter))] public BigInteger LevelPoints { get; private set; }
    [JsonIgnore] public BigInteger Earned => EncounterClaims.Count + LevelPoints;
    [JsonIgnore] public BigInteger Available => Earned - Ranks.Spent;
    public bool IsValid() => EncounterClaims != null && !EncounterClaims.Contains(Guid.Empty) && Ranks.IsValid() && LevelPoints.Sign >= 0 && Available >= 0;
    internal void SetLevelPoints(BigInteger points) => LevelPoints = points;
    public bool TryAward(Guid id) => id != Guid.Empty && EncounterClaims.Add(id);
    public bool CanLearn(PassiveSkillBranch branch) => Enum.IsDefined(branch) && Ranks.Rank(branch) < PassiveSkillTree.MaxRank && Available >= Ranks.Rank(branch) + 1;
    public bool TryLearn(PassiveSkillBranch branch)
    {
        if (!CanLearn(branch)) return false;
        Ranks = Ranks.WithRank(branch, Ranks.Rank(branch) + 1);
        return true;
    }
    internal void Reset() => Ranks = default;
}
