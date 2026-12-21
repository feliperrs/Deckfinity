using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Serialization;

public static class EquipmentProgression
{
    public const int MaxLevel = 100;

    public static int RequiredExperience(int level)
    {
        if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
        return level == MaxLevel ? 0 : 50 + 5 * (level - 1);
    }

    public static bool ValidExperience(int level, int experience) =>
        level >= 1 && level <= MaxLevel && experience >= 0 &&
        (level == MaxLevel ? experience == 0 : experience < RequiredExperience(level));

    public static decimal LevelPotency(int level) => 1m + 0.01m * (level - 1);
    public static BigInteger PotencyPercent(EquipmentItem item) =>
        PrestigeProgression.PotencyPercent(item.Level, item.Prestige);

    public static EquipmentItem Prestige(EquipmentItem item)
    {
        if (item == null || !item.IsValid() || item.Level != MaxLevel)
            throw new ArgumentException("Equipment must reach maximum level before prestige.");
        return item with { Level = 1, Experience = 0, Prestige = item.Prestige + BigInteger.One };
    }

    public static int VictoryExperience(int world, string category) => 2 * BaseVictoryExperience(world, category);

    internal static int BaseVictoryExperience(int world, string category) => (world, category) switch
    {
        (1, "Normal") => 25, (1, "Elite") => 50, (1, "Boss") => 100,
        (2, "Normal") => 40, (2, "Elite") => 80, (2, "Boss") => 150,
        (3, "Normal") => 50, (3, "Elite") => 100, (3, "Boss") => 200,
        _ => throw new ArgumentOutOfRangeException(nameof(world), "Invalid equipment experience encounter.")
    };

    public static EquipmentItem AddExperience(EquipmentItem item, int experience, out int applied)
    {
        if (item == null || !item.IsValid() || experience < 0)
            throw new ArgumentException("Invalid equipment experience.");
        int level = item.Level;
        long remaining = (long)item.Experience + experience;
        while (level < MaxLevel && remaining >= RequiredExperience(level))
        {
            remaining -= RequiredExperience(level);
            level++;
        }
        applied = level == MaxLevel ? experience - (int)remaining : experience;
        return item with { Level = level, Experience = level == MaxLevel ? 0 : (int)remaining };
    }
}

public sealed record EquipmentExperienceGain(Guid ItemId, EquipmentKind Kind, EquipmentRarity Rarity,
    EquipmentSlot Slot, int PreviousLevel, int Level, int Experience, int AppliedExperience,
    [property: JsonConverter(typeof(PrestigeJsonConverter))] BigInteger Prestige = default)
{
    [JsonIgnore] public string Name => EquipmentCatalog.Name(new EquipmentItem(ItemId, Kind, Rarity));
    [JsonIgnore] public bool LeveledUp => Level > PreviousLevel;

    public bool IsValid(int maximumGrant) => ItemId != Guid.Empty && Enum.IsDefined(Kind) &&
        Enum.IsDefined(Rarity) && Enum.IsDefined(Slot) && EquipmentCatalog.Fits(Kind, Slot) &&
        Prestige.Sign >= 0 && PreviousLevel >= 1 && PreviousLevel <= Level &&
        EquipmentProgression.ValidExperience(Level, Experience) &&
        AppliedExperience >= 0 && AppliedExperience <= maximumGrant;
}

public sealed record EquipmentExperienceReceipt(int ExperiencePerItem, List<EquipmentExperienceGain> Gains)
{
    public bool IsValid() => ExperiencePerItem > 0 && Gains != null && Gains.Count <= 10 &&
        Gains.All(gain => gain != null && gain.IsValid(ExperiencePerItem)) &&
        Gains.Select(gain => gain.ItemId).Distinct().Count() == Gains.Count &&
        Gains.Select(gain => gain.Slot).Distinct().Count() == Gains.Count;
}
