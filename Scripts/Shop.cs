using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public record ShopOffer(Artifact? Artifact = null, Consumable? Consumable = null, bool Sold = false,
    ForbiddenMagic? Magic = null, PlayingCard? Playing = null, ArtifactEssence Finish = ArtifactEssence.None)
{
    // Each outcome is half a percentage point. Roll once when the offer is created.
    internal ShopOffer RollEssence(bool doubled = false) => Artifact.HasValue || Playing.HasValue
        ? WithRoll(Random.Shared.Next(doubled ? 100 : 200)) : this;

    internal ShopOffer WithRoll(int roll)
    {
        if (roll is < 0 or >= 200) throw new ArgumentOutOfRangeException(nameof(roll));
        var essence = roll switch
        {
            < 10 => ArtifactEssence.Radiant,
            < 16 => ArtifactEssence.Ethereal,
            < 19 => ArtifactEssence.Iridescent,
            19 when Artifact.HasValue => ArtifactEssence.Abyssal,
            _ => ArtifactEssence.None
        };
        if (Artifact.HasValue) return this with { Finish = essence };
        if (Playing is PlayingCard card)
            return this with { Playing = card with { Essence = (Essence)essence } };
        return this;
    }

    // Rerolls and duplicate checks compare the underlying item, independent of its finish.
    internal ShopOffer BaseOffer() => this with
    {
        Sold = false, Finish = ArtifactEssence.None,
        Playing = Playing is PlayingCard card ? card with { Essence = Essence.None } : null
    };

    internal string EssenceName() => Playing is PlayingCard card && card.Essence != Essence.None
        ? card.Essence.ToString() : Finish == ArtifactEssence.None ? "" : Finish.ToString();

    internal string EssenceDetail() => Playing?.Essence switch
    {
        Essence.Radiant => "Radiant · +50 points when scored",
        Essence.Ethereal => "Ethereal · +10 multiplier when scored",
        Essence.Iridescent => "Iridescent · ×1.5 multiplier when scored",
        _ => Finish.Description()
    };

    public bool IsValid() => Enum.IsDefined(Finish) && (Artifact.HasValue || Finish == ArtifactEssence.None)
        && (Artifact, Consumable, Magic, Playing) switch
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
    [JsonInclude] public bool HasRerolled { get; internal set; }
    public const int SlotCount = 2;
    public const int PackCount = 2;
    [JsonInclude] public Pack[] Packs { get; private set; } = Pack.RandomPair();
    [JsonInclude] public PackOpening Opening { get; internal set; }
    [JsonInclude] public ShopOffer[] Offers { get; private set; } = Array.Empty<ShopOffer>();

    public void AddPack() => Packs = Packs.Append(Pack.Extra(Packs)).ToArray();

    public void AddOffer(ScoreChallenge run) =>
        Offers = Offers.Concat(Draw(run.Artifacts, 1, run)).ToArray();

    public void Roll(ScoreChallenge run) =>
        Offers = Draw(run.Artifacts, run.OfferSlots, run);

    private ShopOffer[] Draw(IReadOnlyCollection<Artifact> owned, int count, ScoreChallenge run)
    {
        var playing = new List<ShopOffer>();
        if (run?.PlayingCardsUnlocked == true)
            foreach (var card in PlayingCard.Standard)
                playing.Add(new ShopOffer(Playing: card));
        var magic = new List<ShopOffer>();
        if (run?.MagicUnlocked == true)
            foreach (var item in Enum.GetValues<ForbiddenMagic>())
                if (run.MagicBlock(item) == null) magic.Add(new ShopOffer(Magic: item));
        var pool = new List<ShopOffer>();
        foreach (var item in Enum.GetValues<Artifact>())
            if (!owned.Contains(item)) pool.Add(new ShopOffer(Artifact: item));
        foreach (var item in Enum.GetValues<Consumable>())
            if (item.IncludeInRoll()) pool.Add(new ShopOffer(Consumable: item));

        // Keep the last pair out of the next roll.
        foreach (var old in Offers)
        {
            var original = old.BaseOffer();
            pool.Remove(original);
            magic.Remove(original);
            playing.Remove(original);
        }
        var next = new ShopOffer[count];
        for (int i = 0; i < next.Length; i++)
        {
            var source = pool;
            if (i == next.Length - 1 && run.MarketSpells is bool spells)
                source = pool.Where(o => o.Consumable is Consumable c && c.IsSpell() == spells).ToList();
            else if (magic.Count > 0 && Random.Shared.Next(100) < MagicCatalog.OfferPercent) source = magic;
            else if (playing.Count > 0 && Random.Shared.Next(100) < PlayingCard.OfferPercent) source = playing;
            int index = CardRarityCatalog.PickIndex(source, CardRarityCatalog.Info);
            next[i] = source[index].RollEssence(run.DoubleEssence);
            source.RemoveAt(index);
        }
        return next;
    }

    public int Find(ShopOffer item) => Array.IndexOf(Offers, item);

    public int FindArtifact(Artifact item) => Array.FindIndex(Offers, o => !o.Sold && o.Artifact == item);

    public void MarkSold(int index) => Offers[index] = Offers[index] with { Sold = true };
}
