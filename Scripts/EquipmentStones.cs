using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Serialization;

public enum StoneKind { Ruby, Sapphire, Emerald, Topaz, Amethyst, Quartz, Amber, Diamond }

public sealed record EquipmentStone(Guid Id, StoneKind Kind, int Level = 1,
    [property: JsonConverter(typeof(PrestigeJsonConverter))] BigInteger Prestige = default, int Experience = 0)
{
    public bool IsValid() => Id != Guid.Empty && Enum.IsDefined(Kind) &&
        StoneProgression.ValidExperience(Level, Experience) && Prestige.Sign >= 0;
}

public sealed record StoneAttachment(Guid EquipmentId, int Index, Guid StoneId);
public sealed record SocketedStone(int Index, EquipmentStone Stone);

public static class StoneCatalog
{
    public const int Capacity = 100;
    public const int SocketPrice = 2;
    public const int Price = 4;
    public const int Resale = 2;
    private static readonly int[] RequiredLevels = { 1, 25, 50 };
    private static readonly string[] Colors =
        { "ff727c", "77b2ff", "70e5a5", "ffd46d", "c79bff", "e6edf7", "ffae62", "9fe8ff" };

    public static string Color(StoneKind kind) => Colors[(int)kind];
    public static int RequiredLevel(int index) => RequiredLevels[index];
    public static int MaximumSockets(EquipmentRarity rarity) =>
        rarity <= EquipmentRarity.Rare ? 1 : rarity <= EquipmentRarity.Mythic ? 2 : 3;
    public static int UnlockedSockets(EquipmentItem item) =>
        item.Prestige.Sign > 0 ? MaximumSockets(item.Rarity) :
            RequiredLevels.Take(MaximumSockets(item.Rarity)).Count(level => item.Level >= level);

    public static bool Fits(StoneKind kind, EquipmentKind equipment) => kind switch
    {
        StoneKind.Amber => equipment == EquipmentKind.LeftFoot,
        StoneKind.Diamond => equipment == EquipmentKind.Shield,
        _ => true
    };

    public static bool ValidSockets(EquipmentItem item, IReadOnlyList<SocketedStone> sockets) =>
        sockets == null || (sockets.Count <= UnlockedSockets(item) &&
            sockets.All(socket => socket?.Stone != null && socket.Stone.IsValid() &&
                socket.Index >= 0 && socket.Index < UnlockedSockets(item) && Fits(socket.Stone.Kind, item.Kind)) &&
            sockets.Select(socket => socket.Index).Distinct().Count() == sockets.Count &&
            sockets.Select(socket => socket.Stone.Id).Distinct().Count() == sockets.Count &&
            sockets.Select(socket => socket.Stone.Kind).Distinct().Count() == sockets.Count);

    public static EquipmentStats Stats(EquipmentStone stone, bool secondaryWeapon = false, decimal mastery = 1m)
    {
        decimal potency = StoneProgression.Potency(stone) * mastery * (secondaryWeapon ? 0.5m : 1m);
        return stone.Kind switch
        {
            StoneKind.Ruby => new(DamageBonus: 0.01m * potency),
            StoneKind.Sapphire => new(Multiplier: 0.10m * potency),
            StoneKind.Emerald => new(CardPoints: 2 * potency),
            StoneKind.Topaz => new(HandBonus: 2 * potency),
            StoneKind.Amethyst => new(DiscardBonus: 2 * potency),
            StoneKind.Quartz => new(CardPoints: potency, HandBonus: potency),
            StoneKind.Amber => new(VictoryCoins: (int)Math.Min(int.MaxValue, Math.Round(potency, MidpointRounding.AwayFromZero))),
            StoneKind.Diamond => new(ShieldResistance: 0.02m * potency),
            _ => default
        };
    }

    public static int DropChance(string category, int difficulty = 1) => CampaignDifficulty.DropChance(category switch { "Boss" => 100, "Elite" => 30, _ => 10 }, difficulty);

    public static EquipmentStone RollDrop(Guid run, int battle, string category, int difficulty = 1)
    {
        var id = EquipmentCatalog.StableId($"{run:N}:{battle}:stone-loot");
        var random = new Random(BitConverter.ToInt32(id.ToByteArray(), 0));
        if (random.Next(100) >= DropChance(category, difficulty)) return null;
        return new EquipmentStone(id, (StoneKind)random.Next(8));
    }

    public static EquipmentStone ShopOffer(Guid run, int completedBattle)
    {
        var id = EquipmentCatalog.StableId($"{run:N}:{completedBattle}:stone-shop");
        return new EquipmentStone(id, (StoneKind)new Random(BitConverter.ToInt32(id.ToByteArray(), 0)).Next(8));
    }
}
