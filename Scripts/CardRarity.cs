using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

public enum CardRarity
{
    Common, Uncommon, Rare, Epic, Legendary, Mythic, Ancient, Divine, Celestial, Transcendent
}

public sealed record CardRarityInfo(CardRarity Rarity, int Weight, double Power);

// A rarity is selected among eligible tiers, then an identity is drawn within that tier.
// The individual weight is relative to other eligible cards of the same rarity.
public static class CardRarityCatalog
{
    private static readonly CardRarityInfo Default = new(CardRarity.Common, 100, 0);
    private sealed record CatalogData(int[] TierWeights, Dictionary<(string, string), CardRarityInfo> Cards);
    private static readonly CatalogData Catalog = Load("catalog.json");
    private static readonly Lazy<CatalogData> EventCatalog = new(() => Load("event-v3.json"));

    private static CatalogData Load(string file)
    {
        using var stream = typeof(CardRarityCatalog).Assembly.GetManifestResourceStream($"Deckfinity.Assets.CardRarity.{file}")
            ?? throw new InvalidOperationException($"Missing rarity catalog {file}");
        using var json = JsonDocument.Parse(stream);
        int[] weights = json.RootElement.GetProperty("TierWeights").EnumerateArray().Select(x => x.GetInt32()).ToArray();
        if (weights.Length != Enum.GetValues<CardRarity>().Length || weights.Any(x => x is < 1 or > 1000000))
            throw new InvalidOperationException("Invalid card rarity weights.");
        var entries = new Dictionary<(string, string), CardRarityInfo>();
        foreach (var entry in json.RootElement.GetProperty("Entries").EnumerateArray())
        {
            var key = (entry.GetProperty("Category").GetString(), entry.GetProperty("Key").GetString());
            if (!Enum.TryParse<CardRarity>(entry.GetProperty("Rarity").GetString(), out var rarity) || !Enum.IsDefined(rarity))
                throw new InvalidOperationException($"Invalid rarity for {key}.");
            int weight = entry.GetProperty("Weight").GetInt32();
            double power = entry.GetProperty("Power").GetDouble();
            if (weight is < 1 or > 1000000 || !double.IsFinite(power) || !entries.TryAdd(key, new(rarity, weight, power)))
                throw new InvalidOperationException($"Invalid or duplicate rarity entry {key}.");
        }
        return new(weights, entries);
    }

    public static CardRarityInfo Info(Artifact item) => Find("Artifacts", item.ToString());
    public static CardRarityInfo Info(Consumable item) => Find(item.IsSpell() ? "Spells" : "Constellations", item.ToString());
    public static CardRarityInfo Info(Blessing item) => Find("Blessings", item.ToString());
    public static CardRarityInfo Info(ForbiddenMagic item) => Find("ForbiddenMagic", item.ToString());
    public static CardRarityInfo Info(ShopOffer offer) => offer.Artifact is Artifact artifact ? Info(artifact) :
        offer.Consumable is Consumable consumable ? Info(consumable) : offer.Magic is ForbiddenMagic magic ? Info(magic) : null;

    private static CardRarityInfo Find(string category, string key) => Catalog.Cards.GetValueOrDefault((category, key), Default);
    public static string Color(CardRarity rarity) => EquipmentCatalog.Color((EquipmentRarity)rarity);
    public static int TierWeight(CardRarity rarity) => Catalog.TierWeights[(int)rarity];
    public static string Label(CardRarityInfo info) => info == null ? "" : $"{info.Rarity} · Weight {info.Weight}";

    public static int PickIndex<T>(IReadOnlyList<T> pool, Func<T, CardRarityInfo> info, Func<int,int> roll = null) =>
        PickIndex(pool, info, Catalog.TierWeights, roll ?? Random.Shared.Next);

    private static int PickIndex<T>(IReadOnlyList<T> pool, Func<T, CardRarityInfo> info, int[] tierWeights, Func<int,int> roll)
    {
        if (pool.Count == 0) throw new ArgumentException("Cannot draw from an empty card pool.", nameof(pool));
        var entries = pool.Select(info).ToArray();
        // Regular playing-card offers keep their original uniform selection.
        if (entries.All(entry => entry == null)) return roll(pool.Count);
        if (entries.Any(entry => entry == null)) throw new ArgumentException("Mixed regular and special card pool.");
        var available = new int[tierWeights.Length];
        foreach (var entry in entries) available[(int)entry.Rarity] += entry.Weight;
        int total = 0;
        for (int tier = 0; tier < available.Length; tier++) if (available[tier] > 0) total += tierWeights[tier];
        int pick = roll(total), selected = 0;
        for (; selected < available.Length; selected++)
        {
            if (available[selected] == 0) continue;
            if (pick < tierWeights[selected]) break;
            pick -= tierWeights[selected];
        }
        int individual = roll(available[selected]);
        for (int i = 0; i < entries.Length; i++)
        {
            if ((int)entries[i].Rarity != selected) continue;
            if (individual < entries[i].Weight) return i;
            individual -= entries[i].Weight;
        }
        throw new InvalidOperationException("Invalid rarity roll.");
    }

    public static T Pick<T>(IReadOnlyList<T> pool, Func<T, CardRarityInfo> info, Func<int,int> roll = null) => pool[PickIndex(pool, info, roll)];

    public static T[] Draw<T>(IEnumerable<T> pool, int count, Func<T, CardRarityInfo> info, Func<int,int> roll = null)
    {
        var available = pool.ToList();
        int size = Math.Clamp(count, 0, available.Count);
        var result = new T[size];
        for (int i = 0; i < size; i++)
        {
            int index = PickIndex(available, info, roll);
            result[i] = available[index];
            available.RemoveAt(index);
        }
        return result;
    }

    // A frozen event table keeps seeded outcomes and claimed receipts reproducible even when
    // the live configurable catalog changes in a future balance pass.
    internal static Consumable PickEvent(IReadOnlyList<Consumable> pool, Random random)
    {
        var catalog = EventCatalog.Value;
        CardRarityInfo InfoFor(Consumable item) => catalog.Cards.GetValueOrDefault((item.IsSpell() ? "Spells" : "Constellations", item.ToString()), Default);
        return pool[PickIndex(pool, InfoFor, catalog.TierWeights, random.Next)];
    }

    internal static bool IsEventIdentity(Consumable item) => EventCatalog.Value.Cards.ContainsKey(
        (item.IsSpell() ? "Spells" : "Constellations", item.ToString()));
}
