using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

public sealed class EquipmentInventory
{
    public const int Capacity = 100;
    [JsonInclude] public List<EquipmentItem> Items { get; private set; } = new();
    [JsonInclude] public Dictionary<EquipmentSlot, Guid> Equipped { get; private set; } = new();
    [JsonInclude] public HashSet<Guid> Claimed { get; private set; } = new();
    [JsonInclude] public Dictionary<Guid, EquipmentExperienceReceipt> ExperienceClaims { get; private set; } = new();
    [JsonInclude] public int Credits { get; private set; }

    public EquipmentItem Find(Guid id) => Items.FirstOrDefault(item => item.Id == id);
    public EquipmentItem At(EquipmentSlot slot) => Equipped.TryGetValue(slot, out var id) ? Find(id) : null;
    public EquipmentSlot? SlotOf(Guid id) => Equipped.Where(pair => pair.Value == id)
        .Select(pair => (EquipmentSlot?)pair.Key).FirstOrDefault();

    public EquipmentLoadout Snapshot() => new(Equipped.Select(pair => new EquippedItem(pair.Key, Find(pair.Value))));

    public bool IsValid() => Items != null && Equipped != null && Claimed != null && ExperienceClaims != null && Credits >= 0 &&
        Items.Count <= Capacity && Items.All(item => item != null && item.IsValid() && Claimed.Contains(item.Id)) &&
        Items.Select(item => item.Id).Distinct().Count() == Items.Count &&
        !Claimed.Contains(Guid.Empty) && Snapshot().IsValid() &&
        ExperienceClaims.All(pair => pair.Key != Guid.Empty && pair.Value != null && pair.Value.IsValid());

    public bool TryAwardExperience(Guid receiptId, EquipmentLoadout battleLoadout, int experience)
    {
        if (receiptId == Guid.Empty || ExperienceClaims.ContainsKey(receiptId) ||
            battleLoadout == null || !battleLoadout.IsValid() || experience <= 0) return false;

        var gains = new List<EquipmentExperienceGain>();
        foreach (var equipped in battleLoadout.Entries)
        {
            int index = Items.FindIndex(item => item.Id == equipped.Item.Id);
            if (index < 0) continue; // An item sold while a saved battle was paused is no longer owned.
            var before = Items[index];
            var after = EquipmentProgression.AddExperience(before, experience, out int applied);
            Items[index] = after;
            gains.Add(new EquipmentExperienceGain(before.Id, before.Kind, before.Rarity, equipped.Slot,
                before.Level, after.Level, after.Experience, applied));
        }
        ExperienceClaims.Add(receiptId, new EquipmentExperienceReceipt(experience, gains));
        return true;
    }

    public bool TryGrant(EquipmentItem item)
    {
        if (item == null || !item.IsValid() || Items.Count >= Capacity || Claimed.Contains(item.Id)) return false;
        Items.Add(item);
        Claimed.Add(item.Id);
        return true;
    }

    public bool TryPurchase(EquipmentItem item)
    {
        if (item == null || !item.IsValid() || Credits < EquipmentCatalog.Price(item.Rarity) || !TryGrant(item))
            return false;
        Credits -= EquipmentCatalog.Price(item.Rarity);
        return true;
    }

    public bool TryEquip(Guid id, EquipmentSlot slot)
    {
        var item = Find(id);
        if (item == null || !Enum.IsDefined(slot) || !EquipmentCatalog.Fits(item.Kind, slot)) return false;
        if (SlotOf(id) is EquipmentSlot previous) Equipped.Remove(previous);
        Equipped[slot] = id;
        return true;
    }

    public bool TryUnequip(EquipmentSlot slot) => Equipped.Remove(slot);

    public bool TrySell(Guid id)
    {
        var item = Find(id);
        if (item == null) return false;
        int resale = EquipmentCatalog.Resale(item.Rarity);
        if (Credits > int.MaxValue - resale) return false;
        if (SlotOf(id) is EquipmentSlot slot) Equipped.Remove(slot);
        Items.Remove(item);
        Credits += resale;
        // Retain the claim ID after sale so a saved encounter cannot award a duplicate.
        return true;
    }
}

public static class EquipmentStore
{
    private static readonly object Gate = new();
    private static string ProfilePath => ProjectSettings.GlobalizePath("user://equipment.json");

    public static EquipmentInventory Load()
    {
        lock (Gate) return LoadFrom(ProfilePath);
    }

    public static bool Update(Func<EquipmentInventory, bool> change, out EquipmentInventory inventory)
    {
        lock (Gate)
        {
            inventory = LoadFrom(ProfilePath);
            if (!change(inventory)) return false;
            SaveTo(ProfilePath, inventory);
            return true;
        }
    }

    public static EquipmentInventory LoadFrom(string path)
    {
        if (!File.Exists(path)) return new EquipmentInventory();
        var inventory = JsonSerializer.Deserialize<EquipmentInventory>(File.ReadAllText(path));
        if (inventory == null || !inventory.IsValid()) throw new InvalidDataException("Invalid equipment inventory.");
        return inventory;
    }

    public static void SaveTo(string path, EquipmentInventory inventory)
    {
        if (!inventory.IsValid()) throw new InvalidDataException("Invalid equipment inventory.");
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(inventory));
        File.Move(temporary, path, true);
    }
}
