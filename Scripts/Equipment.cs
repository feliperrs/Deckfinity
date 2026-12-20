using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;

public enum EquipmentSlot
{
    Head, Eyewear, RightHand, LeftHand, Chest, Legs, RightFoot, LeftFoot, MainWeapon, OffHand
}

public enum EquipmentKind
{
    Head, Eyewear, RightHand, LeftHand, Chest, Legs, RightFoot, LeftFoot, Weapon, Shield
}

public enum EquipmentRarity
{
    Common, Uncommon, Rare, Epic, Legendary, Mythic, Ancient, Divine, Celestial, Transcendent
}

public sealed record EquipmentItem(Guid Id, EquipmentKind Kind, EquipmentRarity Rarity, int Level = 1,
    [property: JsonConverter(typeof(PrestigeJsonConverter))] BigInteger Prestige = default,
    int Experience = 0, EquipmentSkillRanks Skills = default)
{
    public bool IsValid() => Id != Guid.Empty && Enum.IsDefined(Kind) && Enum.IsDefined(Rarity) &&
        EquipmentProgression.ValidExperience(Level, Experience) && Prestige.Sign >= 0 &&
        Skills.IsValid() && EquipmentSkillTree.AvailablePoints(this).Sign >= 0;
}

public readonly record struct EquipmentStats(decimal CardPoints = 0, decimal HandBonus = 0, decimal Multiplier = 0,
    decimal DiscardBonus = 0, int Plays = 0, int Discards = 0, int HandSize = 0, int VictoryCoins = 0,
    decimal DamageBonus = 0, decimal ShieldResistance = 0)
{
    public static EquipmentStats operator +(EquipmentStats a, EquipmentStats b) => new(
        ScoreMath.Add(a.CardPoints, b.CardPoints), ScoreMath.Add(a.HandBonus, b.HandBonus), ScoreMath.Add(a.Multiplier, b.Multiplier),
        ScoreMath.Add(a.DiscardBonus, b.DiscardBonus), a.Plays + b.Plays, a.Discards + b.Discards,
        a.HandSize + b.HandSize, ScoreMath.ClampCoins((long)a.VictoryCoins + b.VictoryCoins),
        ScoreMath.Add(a.DamageBonus, b.DamageBonus), ScoreMath.Add(a.ShieldResistance, b.ShieldResistance));
}

public sealed record EquippedItem(EquipmentSlot Slot, EquipmentItem Item, SocketedStone[] Stones = null);

public sealed class EquipmentLoadout
{
    [JsonInclude] public List<EquippedItem> Entries { get; private set; } = new();

    public EquipmentLoadout() { }
    public EquipmentLoadout(IEnumerable<EquippedItem> entries) =>
        Entries = entries.Select(entry => entry with
        {
            Stones = entry.Stones is { Length: > 0 } ? entry.Stones.ToArray() : null
        }).ToList();

    public bool IsValid() => Entries != null && Entries.Count <= 10 &&
        Entries.All(entry => entry?.Item != null && entry.Item.IsValid() &&
            Enum.IsDefined(entry.Slot) && EquipmentCatalog.Fits(entry.Item.Kind, entry.Slot) &&
            StoneCatalog.ValidSockets(entry.Item, entry.Stones)) &&
        Entries.Select(entry => entry.Slot).Distinct().Count() == Entries.Count &&
        Entries.Select(entry => entry.Item.Id).Distinct().Count() == Entries.Count &&
        Entries.SelectMany(entry => entry.Stones ?? Array.Empty<SocketedStone>())
            .GroupBy(socket => socket.Stone.Id).All(group => group.Count() == 1);

    [JsonIgnore] public EquipmentStats Stats => Entries.Aggregate(new EquipmentStats(),
        (stats, entry) => stats + EquipmentCatalog.Stats(entry.Item, entry.Slot, entry.Stones));

    public EquipmentStats AttackSpecializations(BattleContext battle, int playedCount, int scoringCount) =>
        Entries.Aggregate(new EquipmentStats(), (stats, entry) =>
            stats + EquipmentSkillTree.AttackSpecialization(entry.Item, entry.Slot, battle, playedCount, scoringCount));

    public int VictorySpecializations(string category) =>
        Entries.Sum(entry => EquipmentSkillTree.VictorySpecialization(entry.Item, category));
}

public static class EquipmentCatalog
{
    private static readonly int[] Weights = { 4500, 2500, 1400, 750, 400, 230, 120, 60, 30, 10 };
    private static readonly decimal[] Potencies = { 1m, 1.15m, 1.30m, 1.50m, 1.75m, 2m, 2.25m, 2.50m, 2.75m, 3m };
    private static readonly string[] Colors =
        { "b5bac2", "71de90", "70abff", "ba8cff", "ffad58", "ff6c79", "efce68", "ff9fd8", "78e9ff", "f0bdff" };
    private static readonly string[] Names =
        { "Crown", "Spectacles", "Right Glove", "Left Bracer", "Chestplate", "Trousers", "Right Boot", "Left Boot", "Blade", "Shield" };

    public static string SlotName(EquipmentSlot slot) => slot switch
    {
        EquipmentSlot.RightHand => "Right Hand",
        EquipmentSlot.LeftHand => "Left Hand",
        EquipmentSlot.RightFoot => "Right Foot",
        EquipmentSlot.LeftFoot => "Left Foot",
        EquipmentSlot.MainWeapon => "Main Weapon",
        EquipmentSlot.OffHand => "Off-Hand",
        _ => slot.ToString()
    };

    public static bool Fits(EquipmentKind kind, EquipmentSlot slot) => slot switch
    {
        EquipmentSlot.MainWeapon => kind == EquipmentKind.Weapon,
        EquipmentSlot.OffHand => kind is EquipmentKind.Weapon or EquipmentKind.Shield,
        _ => (int)kind == (int)slot
    };

    public static string Name(EquipmentItem item) => $"{item.Rarity} {Names[(int)item.Kind]}";
    public static string Color(EquipmentRarity rarity) => Colors[(int)rarity];
    public static decimal Potency(EquipmentRarity rarity) => Potencies[(int)rarity];
    public static decimal Potency(EquipmentItem item) => Potency(item.Rarity) *
        PrestigeProgression.CombatPotency(EquipmentProgression.PotencyPercent(item)) * EquipmentSkillTree.PowerFactor(item);
    public static int Price(EquipmentRarity rarity) => 4 + (int)rarity * 2;
    public static int Resale(EquipmentRarity rarity) => Price(rarity) / 2;

    public static EquipmentStats Stats(EquipmentItem item, EquipmentSlot slot, IEnumerable<SocketedStone> stones = null)
    {
        if (!Fits(item.Kind, slot)) return default;
        decimal potency = Potency(item);
        bool secondaryWeapon = item.Kind == EquipmentKind.Weapon && slot == EquipmentSlot.OffHand;
        if (secondaryWeapon) potency *= 0.5m;
        int resource = item.Rarity >= EquipmentRarity.Epic ? 1 : 0;
        decimal Points(int value) => Math.Round(value * potency, MidpointRounding.AwayFromZero);
        var stats = item.Kind switch
        {
            EquipmentKind.Head => new(HandBonus: Points(5)),
            EquipmentKind.Eyewear => new(CardPoints: Points(3)),
            EquipmentKind.RightHand => new(Multiplier: 0.25m * potency),
            EquipmentKind.LeftHand => new(DiscardBonus: Points(5)),
            EquipmentKind.Chest => new(HandBonus: Points(5), Plays: resource),
            EquipmentKind.Legs => new(CardPoints: Points(3), Discards: resource),
            EquipmentKind.RightFoot => new(CardPoints: Points(3), HandSize: resource),
            EquipmentKind.LeftFoot => new(VictoryCoins: (int)Math.Min(int.MaxValue, Points(1))),
            EquipmentKind.Weapon => new(DamageBonus: 0.02m * potency),
            EquipmentKind.Shield => new(ShieldResistance: 0.05m * potency + EquipmentSkillTree.ShieldSpecialization(item)),
            _ => default(EquipmentStats)
        };
        if (stones != null)
            foreach (var socket in stones)
                stats += StoneCatalog.Stats(socket.Stone, secondaryWeapon, EquipmentSkillTree.StoneFactor(item));
        return stats;
    }

    public static string Describe(EquipmentStats stats)
    {
        var lines = new List<string>();
        if (stats.CardPoints > 0) lines.Add($"+{stats.CardPoints:0.##} Card Points");
        if (stats.HandBonus > 0) lines.Add($"+{stats.HandBonus:0.##} Hand Bonus");
        if (stats.Multiplier > 0) lines.Add($"+{stats.Multiplier:0.####} Multiplier");
        if (stats.DiscardBonus > 0) lines.Add($"+{stats.DiscardBonus:0.##} Hand Bonus after a discard");
        if (stats.Plays > 0) lines.Add($"+{stats.Plays} play per battle");
        if (stats.Discards > 0) lines.Add($"+{stats.Discards} discard per battle");
        if (stats.HandSize > 0) lines.Add($"+{stats.HandSize} hand size");
        if (stats.VictoryCoins > 0) lines.Add($"+{stats.VictoryCoins} coins on victory");
        if (stats.DamageBonus > 0) lines.Add($"+{stats.DamageBonus * 100:0.##}% damage");
        if (stats.ShieldResistance > 0)
            lines.Add($"Mitigates enemy score and damage penalties ({stats.ShieldResistance * 100:0.##}% shield resistance)");
        return lines.Count == 0 ? "No bonuses" : string.Join("\n", lines);
    }

    // Stable IDs and rolls make a previously saved battle or shop safe to replay.
    public static Guid StableId(string key) => new(SHA256.HashData(Encoding.UTF8.GetBytes(key)).AsSpan(0, 16));

    private static Random RandomFor(Guid id) => new(BitConverter.ToInt32(id.ToByteArray(), 0));

    public static int DropChance(string category, int difficulty = 1) => CampaignDifficulty.DropChance(category switch { "Boss" => 100, "Elite" => 40, _ => 15 }, difficulty);

    public static EquipmentRarity MaximumRarity(int world, bool boss) => world switch
    {
        1 => boss ? EquipmentRarity.Legendary : EquipmentRarity.Epic,
        2 => boss ? EquipmentRarity.Divine : EquipmentRarity.Ancient,
        3 => boss ? EquipmentRarity.Transcendent : EquipmentRarity.Celestial,
        _ => throw new ArgumentOutOfRangeException(nameof(world))
    };

    public static EquipmentItem RollDrop(Guid run, int battle, string category, int difficulty = 1)
    {
        var id = StableId($"{run:N}:{battle}:loot");
        var random = RandomFor(id);
        if (random.Next(100) >= DropChance(category, difficulty)) return null;
        return Roll(id, random, MaximumRarity(EndlessCampaign.RewardWorld(Campaign.WorldNumber(battle)), category == "Boss"));
    }

    public static EquipmentItem ShopOffer(Guid run, int completedBattle)
    {
        var id = StableId($"{run:N}:{completedBattle}:shop");
        return Roll(id, RandomFor(id), MaximumRarity(EndlessCampaign.RewardWorld(Campaign.WorldNumber(completedBattle + 1)), false));
    }

    public static EquipmentItem EventReward(Guid id, int world, EquipmentRarity minimum, EquipmentRarity? maximum = null)
    {
        int first = (int)minimum, last = Math.Min((int)(maximum ?? EquipmentRarity.Transcendent), (int)MaximumRarity(world, false));
        if (first < 0 || first > last) throw new ArgumentOutOfRangeException(nameof(minimum));
        var random = RandomFor(id);
        int roll = random.Next(Weights.Skip(first).Take(last - first + 1).Sum());
        int index = first;
        while (roll >= Weights[index]) roll -= Weights[index++];
        return new EquipmentItem(id, (EquipmentKind)random.Next(10), (EquipmentRarity)index);
    }

    private static EquipmentItem Roll(Guid id, Random random, EquipmentRarity maximum)
    {
        int roll = random.Next(Weights.Take((int)maximum + 1).Sum());
        int index = 0;
        while (roll >= Weights[index]) roll -= Weights[index++];
        return new EquipmentItem(id, (EquipmentKind)random.Next(10), (EquipmentRarity)index);
    }
}
