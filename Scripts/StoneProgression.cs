using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Serialization;

public static class StoneProgression
{
    public const int MaxLevel = 100;

    public static int RequiredExperience(int level)
    {
        if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
        return level == MaxLevel ? 0 : 20 + 2 * (level - 1);
    }

    public static bool ValidExperience(int level, int experience) =>
        level >= 1 && level <= MaxLevel && experience >= 0 &&
        (level == MaxLevel ? experience == 0 : experience < RequiredExperience(level));

    public static BigInteger PotencyPercent(EquipmentStone stone) => 100 + stone.Level - 1 + 10 * stone.Prestige;

    public static decimal Potency(EquipmentStone stone)
    {
        // Preserve exact prestige and potency percentages. Combat uses decimal values with
        // headroom for the aggregate of thirty stones.
        var percent = BigInteger.Min(PotencyPercent(stone), new BigInteger(decimal.MaxValue));
        return (decimal)percent / 100m;
    }

    public static int VictoryExperience(int world, string category) =>
        EquipmentProgression.VictoryExperience(world, category);

    public static EquipmentStone AddExperience(EquipmentStone stone, int experience, out int applied)
    {
        if (stone == null || !stone.IsValid() || experience < 0) throw new ArgumentException("Invalid stone experience.");
        int level = stone.Level;
        long remaining = (long)stone.Experience + experience;
        while (level < MaxLevel && remaining >= RequiredExperience(level))
        {
            remaining -= RequiredExperience(level);
            level++;
        }
        applied = level == MaxLevel ? experience - (int)remaining : experience;
        return stone with { Level = level, Experience = level == MaxLevel ? 0 : (int)remaining };
    }

    public static EquipmentStone Prestige(EquipmentStone stone)
    {
        if (stone == null || !stone.IsValid() || stone.Level != MaxLevel)
            throw new ArgumentException("Stone must reach maximum level before prestige.");
        return stone with { Level = 1, Experience = 0, Prestige = stone.Prestige + BigInteger.One };
    }
}

public sealed record StoneExperienceGain(Guid StoneId, StoneKind Kind, EquipmentSlot Slot, int SocketIndex,
    [property: JsonConverter(typeof(PrestigeJsonConverter))] BigInteger Prestige,
    int PreviousLevel, int Level, int Experience, int AppliedExperience)
{
    [JsonIgnore] public bool LeveledUp => Level > PreviousLevel;
    public bool IsValid(int maximumGrant) => StoneId != Guid.Empty && Enum.IsDefined(Kind) &&
        Enum.IsDefined(Slot) && SocketIndex is >= 0 and < 3 && Prestige.Sign >= 0 &&
        PreviousLevel >= 1 && PreviousLevel <= Level && StoneProgression.ValidExperience(Level, Experience) &&
        AppliedExperience >= 0 && AppliedExperience <= maximumGrant;
}

public sealed record StoneExperienceReceipt(int ExperiencePerStone, List<StoneExperienceGain> Gains)
{
    public bool IsValid() => ExperiencePerStone > 0 && Gains != null && Gains.Count <= 30 &&
        Gains.All(gain => gain != null && gain.IsValid(ExperiencePerStone)) &&
        Gains.Select(gain => gain.StoneId).Distinct().Count() == Gains.Count &&
        Gains.Select(gain => (gain.Slot, gain.SocketIndex)).Distinct().Count() == Gains.Count;
}
