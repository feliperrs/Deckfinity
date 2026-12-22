using System;
using System.Linq;
using System.Text.Json.Serialization;

public partial class ScoreChallenge
{
    [JsonInclude] internal Consumable? LastSpell { get; private set; }
    [JsonInclude] internal Artifact[] DiscoveryOptions { get; private set; } = [];
    [JsonInclude] internal Consumable[] DivinationOptions { get; private set; } = [];

    private Artifact[] SummonPool() => Enum.GetValues<Artifact>()
        .Where(a => !Artifacts.Contains(a) && !(CurrentShop?.Offers.Any(o => !o.Sold && o.Artifact == a) ?? false))
        .ToArray();

    public string CreationBlock(Consumable item, bool stored)
    {
        if (item == Consumable.Genesis) return null;
        if (item == Consumable.Echoes && LastSpell == null) return "Cast another Spell first";
        if (item is Consumable.Summon or Consumable.Discovery)
        {
            if (Artifacts.Count >= ArtifactSlots) return "No free Artifact slot";
            return SummonPool().Length < (item == Consumable.Discovery ? 3 : 1) ? "Not enough available Artifacts" : null;
        }

        // Using a stored Spell frees its slot before rewards are created.
        int available = ConsumableSlots - Consumables.Count + (stored ? 1 : 0);
        if (item == Consumable.Alchemy && available < 2) return "Requires 2 free consumable slots";
        return available < 1 ? "No free consumable slot" : null;
    }

    // Cancel and reload preserve eligible options until a reward is claimed.
    internal ShopOffer[] SpellOptions(Consumable item)
    {
        if (item == Consumable.Discovery)
        {
            var pool = SummonPool();
            var kept = DiscoveryOptions.Intersect(pool).ToArray();
            if (kept.Length < 3)
            {
                DiscoveryOptions = kept.Concat(CardRarityCatalog.Draw(pool.Except(kept), 3 - kept.Length, CardRarityCatalog.Info)).ToArray();
            }
            return DiscoveryOptions.Select(a => new ShopOffer(Artifact: a)).ToArray();
        }
        if (item != Consumable.Divination) throw new ArgumentOutOfRangeException(nameof(item));
        if (DivinationOptions.Length == 0)
        {
            var pool = ConsumableCatalog.Constellations().ToArray();
            DivinationOptions = CardRarityCatalog.Draw(pool, 3, CardRarityCatalog.Info);
        }
        return DivinationOptions.Select(c => new ShopOffer(Consumable: c)).ToArray();
    }

    internal bool TryChooseSpell(Consumable item, int? slot, ShopOffer choice, Deck drawPile)
    {
        if (!item.RequiresChoice() || choice == null || !choice.IsValid()) return false;
        if (slot is int index)
        {
            if (index < 0 || index >= Consumables.Count || Consumables[index] != item ||
                CreationBlock(item, true) != null) return false;
        }
        else if (PurchaseBlock(item, true) != null) return false;
        if (item == Consumable.Genesis)
        {
            if (choice.Playing is not PlayingCard card || !PlayingCard.Standard.Contains(card) ||
                (CurrentShop == null && drawPile == null)) return false;
        }
        else if (!SpellOptions(item).Contains(choice)) return false;

        if (!slot.HasValue)
        {
            int offer = CurrentShop.Find(new ShopOffer(Consumable: item));
            PayForPurchase(CardPrice(item.Info().Price));
            CountConsumable(item, "Purchased");
            CurrentShop.MarkSold(offer);
        }
        FinishCast(item, slot, choice, drawPile);
        return true;
    }

    private void CreateRewards(Consumable item, ShopOffer choice, Deck drawPile)
    {
        void AddRandom(bool spells, int limit)
        {
            int count = Math.Min(limit, ConsumableSlots - Consumables.Count);
            var pool = Enum.GetValues<Consumable>().Where(c => c.IsSpell() == spells && c.IncludeInRoll()).ToArray();
            Consumables.AddRange(CardRarityCatalog.Draw(pool, count, CardRarityCatalog.Info));
        }

        switch (item)
        {
            case Consumable.Echoes:
                Consumables.Add(LastSpell.Value);
                break;
            case Consumable.Divination:
                Consumables.Add(choice.Consumable.Value);
                DivinationOptions = [];
                break;
            case Consumable.Discovery:
                Artifacts.Add(choice.Artifact.Value);
                DiscoveryOptions = [];
                break;
            case Consumable.Genesis:
                // Genesis always creates the exact unmodified card shown in the preview.
                var card = choice.Playing.Value;
                RunCards.Add(card);
                if (CurrentShop == null) drawPile.InsertRandomly(card.CreateCopy());
                break;
            case Consumable.Orbit:
                Consumables.Add(Consumable.Twins);
                break;
            case Consumable.Conjure:
                AddRandom(true, 2);
                break;
            case Consumable.Stargaze:
                AddRandom(false, 2);
                break;
            case Consumable.Alchemy:
                AddRandom(true, 1);
                AddRandom(false, 1);
                break;
            case Consumable.Summon:
                var pool = SummonPool();
                Artifacts.Add(CardRarityCatalog.Pick(pool, CardRarityCatalog.Info));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(item));
        }
    }
}
