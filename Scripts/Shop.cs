using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public record ShopOffer(Artifact? Artifact = null, Consumable? Consumable = null, bool Sold = false,
    ForbiddenMagic? Magic = null)
{
    public bool IsValid() => (Artifact, Consumable, Magic) switch
    {
        ({ } artifact, null, null) => Enum.IsDefined(artifact),
        (null, { } consumable, null) => Enum.IsDefined(consumable),
        (null, null, { } magic) => Enum.IsDefined(magic),
        _ => false
    };
}

public class Shop
{
    public const int SlotCount = 2;
    public const int PackCount = 2;
    [JsonInclude] public Pack[] Packs { get; private set; } = Pack.RandomPair();
    [JsonInclude] public PackOpening Opening { get; internal set; }
    [JsonInclude] public ShopOffer[] Offers { get; private set; } = Array.Empty<ShopOffer>();

    public void AddPack() => Packs = Packs.Append(Pack.Extra(Packs)).ToArray();

    public void AddOffer(IReadOnlyCollection<Artifact> owned) =>
        Offers = Offers.Concat(Draw(owned, 1)).ToArray();

    public void Roll(IReadOnlyCollection<Artifact> owned, int count, bool magicUnlocked) =>
        Offers = Draw(owned, count, magicUnlocked);

    private ShopOffer[] Draw(IReadOnlyCollection<Artifact> owned, int count, bool magicUnlocked = false)
    {
        var magic = new List<ShopOffer>();
        if (magicUnlocked)
            foreach (var item in Enum.GetValues<ForbiddenMagic>())
                magic.Add(new ShopOffer(Magic: item));
        var pool = new List<ShopOffer>();
        foreach (var item in Enum.GetValues<Artifact>())
            if (!owned.Contains(item)) pool.Add(new ShopOffer(Artifact: item));
        foreach (var item in Enum.GetValues<Consumable>())
            pool.Add(new ShopOffer(Consumable: item));

        // Keep the last pair out of the next roll.
        foreach (var old in Offers)
        {
            pool.Remove(old with { Sold = false });
            magic.Remove(old with { Sold = false });
        }
        var next = new ShopOffer[count];
        for (int i = 0; i < next.Length; i++)
        {
            var source = magic.Count > 0 && Random.Shared.Next(100) < MagicCatalog.OfferPercent ? magic : pool;
            int index = Random.Shared.Next(source.Count);
            next[i] = source[index];
            source.RemoveAt(index);
        }
        return next;
    }

    public int Find(ShopOffer item) => Array.IndexOf(Offers, item);

    public void MarkSold(int index) => Offers[index] = Offers[index] with { Sold = true };
}
