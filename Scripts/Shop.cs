using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public record ShopOffer(Artifact? Artifact = null, Consumable? Consumable = null, bool Sold = false,
    ForbiddenMagic? Magic = null, PlayingCard? Playing = null)
{
    public bool IsValid() => (Artifact, Consumable, Magic, Playing) switch
    {
        ({ } artifact, null, null, null) => Enum.IsDefined(artifact),
        (null, { } consumable, null, null) => Enum.IsDefined(consumable),
        (null, null, { } magic, null) => Enum.IsDefined(magic),
        (null, null, null, { } card) => card.IsValid(),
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

    public void Roll(ScoreChallenge run) =>
        Offers = Draw(run.Artifacts, run.OfferSlots, run.MagicUnlocked, run.PlayingCardsUnlocked);

    private ShopOffer[] Draw(IReadOnlyCollection<Artifact> owned, int count, bool magicUnlocked = false,
        bool playingUnlocked = false)
    {
        var playing = new List<ShopOffer>();
        if (playingUnlocked)
            foreach (var card in PlayingCard.Standard)
                playing.Add(new ShopOffer(Playing: card));
        var magic = new List<ShopOffer>();
        if (magicUnlocked)
            foreach (var item in Enum.GetValues<ForbiddenMagic>())
                magic.Add(new ShopOffer(Magic: item));
        var pool = new List<ShopOffer>();
        foreach (var item in Enum.GetValues<Artifact>())
            if (!owned.Contains(item)) pool.Add(new ShopOffer(Artifact: item));
        foreach (var item in Enum.GetValues<Consumable>())
            if (item.IncludeInRoll()) pool.Add(new ShopOffer(Consumable: item));

        // Keep the last pair out of the next roll.
        foreach (var old in Offers)
        {
            pool.Remove(old with { Sold = false });
            magic.Remove(old with { Sold = false });
            playing.Remove(old with { Sold = false });
        }
        var next = new ShopOffer[count];
        for (int i = 0; i < next.Length; i++)
        {
            var source = pool;
            if (magic.Count > 0 && Random.Shared.Next(100) < MagicCatalog.OfferPercent) source = magic;
            else if (playing.Count > 0 && Random.Shared.Next(100) < PlayingCard.OfferPercent) source = playing;
            int index = Random.Shared.Next(source.Count);
            next[i] = source[index];
            source.RemoveAt(index);
        }
        return next;
    }

    public int Find(ShopOffer item) => Array.IndexOf(Offers, item);

    public void MarkSold(int index) => Offers[index] = Offers[index] with { Sold = true };
}
