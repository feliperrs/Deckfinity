using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public enum PackKind { Artifact, Spell, Constellation, ForbiddenMagic, PlayingCard }
public enum PackTier { Basic, Standard, Premium, Ultimate }

public record Pack(PackKind Kind, PackTier Tier, int Artwork, bool Sold = false)
{
    [JsonIgnore] public string Category => Kind switch
    {
        PackKind.ForbiddenMagic => "Forbidden Magic",
        PackKind.PlayingCard => "Playing Card",
        _ => Kind.ToString()
    };
    [JsonIgnore] public bool NeedsSlots => Kind is PackKind.Artifact or PackKind.Spell or PackKind.Constellation;
    [JsonIgnore] public int Size => Tier switch { PackTier.Basic => 2, PackTier.Standard => 3, _ => 5 };
    [JsonIgnore] public int Picks => Tier == PackTier.Ultimate ? 2 : 1;
    [JsonIgnore] public int Price => Tier switch
    {
        PackTier.Basic => 4, PackTier.Standard => 5, PackTier.Premium => 6, _ => 8
    };

    private static Pack[] ShuffledPool()
    {
        var pool = (from kind in Enum.GetValues<PackKind>()
                    from tier in Enum.GetValues<PackTier>()
                    select new Pack(kind, tier, Random.Shared.Next(3))).ToArray();
        Random.Shared.Shuffle(pool);
        return pool;
    }

    public static Pack[] RandomPair() => ShuffledPool()[..Shop.PackCount];

    public static Pack Extra(Pack[] current) => ShuffledPool().First(candidate =>
        !current.Any(p => p.Kind == candidate.Kind && p.Tier == candidate.Tier));

    public ShopOffer[] Pool(IReadOnlyCollection<Artifact> owned)
    {
        if (Kind == PackKind.PlayingCard)
            return PlayingCard.Standard.Select(c => new ShopOffer(Playing: c)).ToArray();
        if (Kind == PackKind.ForbiddenMagic)
            return Enum.GetValues<ForbiddenMagic>().Select(m => new ShopOffer(Magic: m)).ToArray();
        if (Kind == PackKind.Artifact)
            return Enum.GetValues<Artifact>().Where(a => !owned.Contains(a))
                .Select(a => new ShopOffer(Artifact: a)).ToArray();
        return Enum.GetValues<Consumable>().Where(c => c.IsSpell() == (Kind == PackKind.Spell))
            .Select(c => new ShopOffer(Consumable: c)).ToArray();
    }
}

public record PackOpening(int Slot, ShopOffer[] Cards, List<int> Selected, int Claimed = 0, bool ExtraPick = false);

public partial class ScoreChallenge
{
    public int PackSize(Pack pack) => pack.Size + Bonus(Blessing.DivineSelection);

    private int FreePackSlots(Pack pack) => pack.Kind == PackKind.Artifact
        ? ArtifactSlots - Artifacts.Count : ConsumableSlots - Consumables.Count;

    public string PackBlock(int slot)
    {
        if (CurrentShop == null || CurrentShop.Opening != null ||
            slot < 0 || slot >= CurrentShop.Packs.Length) return "Unavailable";
        var pack = CurrentShop.Packs[slot];
        if (pack.Sold) return "Purchased";
        if (Coins < PackPrice(pack.Price)) return "Not enough coins";
        if (!pack.NeedsSlots) return null;
        if (FreePackSlots(pack) < pack.Picks) return $"Free up {pack.Picks} {(pack.Kind == PackKind.Artifact ? "Artifact" : "consumable")} slot(s)";
        return null;
    }

    public bool TryOpenPack(int slot)
    {
        if (PackBlock(slot) != null) return false;
        var pack = CurrentShop.Packs[slot];
        var pool = pack.Pool(Artifacts);
        if (pack.Kind == PackKind.ForbiddenMagic)
            pool = pool.Where(o => MagicBlock(o.Magic.Value) == null).ToArray();
        if (pack.Kind == PackKind.Spell)
            pool = pool.Where(o => o.Consumable.Value.IncludeInRoll()).ToArray();
        if (pool.Length < PackSize(pack)) return false;
        PayForPurchase(PackPrice(pack.Price));
        CountStat("Packs", $"{pack.Kind} / {pack.Tier}", "Opened");
        CurrentShop.Packs[slot] = pack with { Sold = true };
        var choices = CardRarityCatalog.Draw(pool, PackSize(pack), CardRarityCatalog.Info)
            .Select(offer => offer.RollEssence(DoubleEssence)).ToArray();
        bool extra = (!pack.NeedsSlots || FreePackSlots(pack) > pack.Picks) && RollBlessing(Blessing.DoubleFortune, 20);
        CurrentShop.Opening = new PackOpening(slot, choices, new List<int>(), ExtraPick: extra);
        Grow(Artifact.Hoarder);
        return true;
    }

    public void TogglePick(int index)
    {
        var opening = CurrentShop?.Opening;
        if (opening == null || index < 0 || index >= opening.Cards.Length) return;
        if (opening.Cards[index].Magic is ForbiddenMagic magic && MagicBlock(magic) != null) return;
        bool deselect = opening.Selected.Contains(index);
        opening.Selected.Clear();
        if (!deselect) opening.Selected.Add(index);
    }

    public bool TryFinishPack(bool skip)
    {
        var opening = CurrentShop?.Opening;
        if (opening == null) return false;
        if (!skip)
        {
            var pack = CurrentShop.Packs[opening.Slot];
            if (opening.Selected.Count != 1 || !ValidPacks()) return false;
            int index = opening.Selected[0];
            var card = opening.Cards[index];
            CountStat("Packs", $"{pack.Kind} / {pack.Tier}", "Rewards selected");
            if (card.Artifact.HasValue) AcquireArtifact(card);
            else if (card.Magic is ForbiddenMagic magic)
            {
                if (MagicBlock(magic) != null) return false;
                ApplyMagic(magic);
            }
            else if (card.Playing is PlayingCard playing) AcquirePlayingCard(playing);
            else Consumables.Add(card.Consumable.Value);

            // Save only the remaining options so a confirmed effect cannot run twice.
            if (opening.Claimed + 1 < pack.Picks + (opening.ExtraPick ? 1 : 0))
            {
                var remaining = opening.Cards.Where((_, i) => i != index).ToArray();
                CurrentShop.Opening = opening with { Cards = remaining, Selected = new(), Claimed = opening.Claimed + 1 };
                TrackStatisticsInventory();
                return true;
            }
        }
        if (skip) CountStat("Packs", $"{CurrentShop.Packs[opening.Slot].Kind} / {CurrentShop.Packs[opening.Slot].Tier}", "Skipped");
        CurrentShop.Opening = null;
        TrackStatisticsInventory();
        return true;
    }

    public bool ValidPacks()
    {
        var packs = CurrentShop.Packs;
        if (packs == null || packs.Length != PackSlots || packs.Any(p => p == null ||
            !Enum.IsDefined(p.Kind) || !Enum.IsDefined(p.Tier) || p.Artwork is < 0 or > 2)) return false;
        var opening = CurrentShop.Opening;
        if (opening == null) return true;
        if (opening.Slot < 0 || opening.Slot >= packs.Length) return false;
        var pack = packs[opening.Slot];
        var pool = pack.Pool(Artifacts);
        if (opening.ExtraPick && Bonus(Blessing.DoubleFortune) == 0) return false;
        int picks = pack.Picks + (opening.ExtraPick ? 1 : 0);
        return pack.Sold && opening.Claimed >= 0 && opening.Claimed < picks &&
            (!pack.NeedsSlots || FreePackSlots(pack) >= picks - opening.Claimed) &&
            opening.Cards?.Length == PackSize(pack) - opening.Claimed &&
            opening.Cards.All(o => o != null && !o.Sold && o.IsValid() && pool.Contains(o.BaseOffer())) &&
            opening.Cards.Select(o => o.BaseOffer()).Distinct().Count() == opening.Cards.Length &&
            opening.Selected is { Count: <= 1 } &&
            opening.Selected.All(i => i >= 0 && i < opening.Cards.Length);
    }
}
