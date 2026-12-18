using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public record ShopOffer(Artifact? Artifact = null, Consumable? Consumable = null, bool Sold = false)
{
    public bool IsValid() => (Artifact, Consumable) switch
    {
        ({ } artifact, null) => Enum.IsDefined(artifact),
        (null, { } consumable) => Enum.IsDefined(consumable),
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

    public void Roll(IReadOnlyCollection<Artifact> owned, int count) => Offers = Draw(owned, count);

    private ShopOffer[] Draw(IReadOnlyCollection<Artifact> owned, int count)
    {
        // Playing cards and Forbidden Magic stay locked until their Blessings are implemented.
        var pool = new List<ShopOffer>();
        foreach (var item in Enum.GetValues<Artifact>())
            if (!owned.Contains(item)) pool.Add(new ShopOffer(Artifact: item));
        foreach (var item in Enum.GetValues<Consumable>())
            pool.Add(new ShopOffer(Consumable: item));

        // Keep the last pair out of the next roll.
        foreach (var old in Offers)
            pool.Remove(old with { Sold = false });
        var next = new ShopOffer[count];
        for (int i = 0; i < next.Length; i++)
        {
            int index = Random.Shared.Next(pool.Count);
            next[i] = pool[index];
            pool.RemoveAt(index);
        }
        return next;
    }

    public int Find(ShopOffer item) => Array.IndexOf(Offers, item);

    public void MarkSold(int index) => Offers[index] = Offers[index] with { Sold = true };
}
