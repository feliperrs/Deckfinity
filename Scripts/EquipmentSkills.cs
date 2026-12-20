using System;
using System.Numerics;
using System.Text.Json.Serialization;

public enum EquipmentSkillBranch { Power, Specialization, StoneMastery }

public readonly record struct EquipmentSkillRanks(int Power = 0, int Specialization = 0, int StoneMastery = 0)
{
    public int Rank(EquipmentSkillBranch branch) => branch switch
    {
        EquipmentSkillBranch.Power => Power,
        EquipmentSkillBranch.Specialization => Specialization,
        EquipmentSkillBranch.StoneMastery => StoneMastery,
        _ => throw new ArgumentOutOfRangeException(nameof(branch))
    };

    public EquipmentSkillRanks WithRank(EquipmentSkillBranch branch, int rank) => branch switch
    {
        EquipmentSkillBranch.Power => this with { Power = rank },
        EquipmentSkillBranch.Specialization => this with { Specialization = rank },
        EquipmentSkillBranch.StoneMastery => this with { StoneMastery = rank },
        _ => throw new ArgumentOutOfRangeException(nameof(branch))
    };

    [JsonIgnore] public int Spent => CostThrough(Power) + CostThrough(Specialization) + CostThrough(StoneMastery);
    private static int CostThrough(int rank) => rank * (rank + 1) / 2;
    public bool IsValid() => Power is >= 0 and <= 5 && Specialization is >= 0 and <= 5 && StoneMastery is >= 0 and <= 5;
}

public static class EquipmentSkillTree
{
    public const int MaxRank = 5;
    public const int ResetPrice = 5;
    public const int PointsPerCycle = 20;

    public static BigInteger EarnedPoints(EquipmentItem item) => item.Prestige * PointsPerCycle + item.Level / 5;
    public static BigInteger AvailablePoints(EquipmentItem item) => EarnedPoints(item) - item.Skills.Spent;
    public static int NextCost(EquipmentItem item, EquipmentSkillBranch branch) => item.Skills.Rank(branch) + 1;
    public static decimal PowerFactor(EquipmentItem item) => 1m + 0.04m * item.Skills.Power;
    public static decimal StoneFactor(EquipmentItem item) => 1m + 0.05m * item.Skills.StoneMastery;

    public static string BranchName(EquipmentSkillBranch branch) => branch == EquipmentSkillBranch.StoneMastery
        ? "Stone Mastery" : branch.ToString();

    public static string EffectPerRank(EquipmentKind kind, EquipmentSkillBranch branch) => branch switch
    {
        EquipmentSkillBranch.Power => "+4% base equipment potency",
        EquipmentSkillBranch.StoneMastery => "+5% socketed stone potency",
        _ => kind switch
        {
            EquipmentKind.Head => "+2 Hand Bonus on first attack",
            EquipmentKind.Eyewear => "+1 Card Point per scoring card",
            EquipmentKind.RightHand => "+0.05 Mult on five-card plays",
            EquipmentKind.LeftHand => "+2 Hand Bonus after a discard",
            EquipmentKind.Chest => "+2 Hand Bonus on last play",
            EquipmentKind.Legs => "+1 Card Point with a discard left",
            EquipmentKind.RightFoot => "+1 Card Point on five-card plays",
            EquipmentKind.LeftFoot => "+1 coin on elite or boss victory",
            EquipmentKind.Weapon => "+0.25% damage on first attack",
            EquipmentKind.Shield => "+0.5 percentage points of resistance",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        }
    };

    public static EquipmentStats AttackSpecialization(EquipmentItem item, EquipmentSlot slot,
        BattleContext battle, int playedCount, int scoringCount)
    {
        int rank = item.Skills.Specialization;
        if (rank == 0 || playedCount == 0) return default;
        return item.Kind switch
        {
            EquipmentKind.Head when battle.PreviousPlays == 0 => new(HandBonus: 2 * rank),
            EquipmentKind.Eyewear => new(CardPoints: rank * scoringCount),
            EquipmentKind.RightHand when playedCount == 5 => new(Multiplier: 0.05m * rank),
            EquipmentKind.LeftHand when battle.HasDiscarded => new(HandBonus: 2 * rank),
            EquipmentKind.Chest when battle.PlaysRemaining == 1 => new(HandBonus: 2 * rank),
            EquipmentKind.Legs when battle.DiscardsRemaining > 0 => new(CardPoints: rank),
            EquipmentKind.RightFoot when playedCount == 5 => new(CardPoints: rank),
            EquipmentKind.Weapon when battle.PreviousPlays == 0 =>
                new(DamageBonus: 0.0025m * rank * (slot == EquipmentSlot.OffHand ? 0.5m : 1m)),
            _ => default
        };
    }

    public static int VictorySpecialization(EquipmentItem item, string category) =>
        item.Kind == EquipmentKind.LeftFoot && category is "Elite" or "Boss" ? item.Skills.Specialization : 0;

    public static decimal ShieldSpecialization(EquipmentItem item) =>
        item.Kind == EquipmentKind.Shield ? 0.005m * item.Skills.Specialization : 0;
}
