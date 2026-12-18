using System.Collections.Generic;
using System.Text.Json.Serialization;

public enum Consumable { Rose, Orbit, Twins, Beacon, Clover, Ruby, Shade, Scales, River, Arrow }

public record ConsumableInfo(int Price, string Description)
{
    public int Resale => System.Math.Max(1, Price / 2);
}

public static class ConsumableCatalog
{
    public const int Capacity = 2;

    public static Suit? TargetSuit(this Consumable item) => item switch
    {
        Consumable.Rose => Suit.Hearts,
        Consumable.Clover => Suit.Clubs,
        Consumable.Ruby => Suit.Diamonds,
        Consumable.Shade => Suit.Spades,
        _ => null
    };

    public static bool IsSpell(this Consumable item) => item == Consumable.Orbit || item.TargetSuit() != null;

    public static ConsumableInfo Info(this Consumable item) => item switch
    {
        Consumable.Rose => new(3, "Turn one selected card into\na Heart for this battle."),
        Consumable.Clover => new(3, "Turn one selected card into\na Club for this battle."),
        Consumable.Ruby => new(3, "Turn one selected card into\na Diamond for this battle."),
        Consumable.Shade => new(3, "Turn one selected card into\na Spade for this battle."),
        Consumable.Scales => new(4, "Two Pair gains +5 hand bonus\nfor this run."),
        Consumable.River => new(4, "Flush gains +5 hand bonus\nfor this run."),
        Consumable.Arrow => new(4, "Straight gains +5 hand bonus\nfor this run."),
        Consumable.Orbit => new(4, "Create and store one\nTwins Constellation."),
        Consumable.Twins => new(4, "Pair gains +5 hand bonus\nfor this run."),
        Consumable.Beacon => new(3, "High Card gains +5 hand bonus\nfor this run."),
        _ => throw new System.ArgumentOutOfRangeException(nameof(item))
    };
}

public partial class ScoreChallenge
{
    [JsonInclude] internal List<Consumable> Consumables { get; private set; } = new();
    [JsonInclude] public int PairUpgrades { get; private set; }
    [JsonInclude] public int HighCardUpgrades { get; private set; }
    [JsonInclude] public int TwoPairUpgrades { get; private set; }
    [JsonInclude] public int FlushUpgrades { get; private set; }
    [JsonInclude] public int StraightUpgrades { get; private set; }

    public ScorePreview WithConstellations(ScorePreview score)
    {
        int upgrades = score.Combination switch
        {
            "Pair" => PairUpgrades,
            "High Card" => HighCardUpgrades,
            "Two Pair" => TwoPairUpgrades,
            "Flush" => FlushUpgrades,
            "Straight" => StraightUpgrades,
            _ => 0
        };
        return score with { HandBonus = score.HandBonus + 5 * upgrades };
    }

    // A stored Orbit frees its own slot. Buy & Use must find an empty slot first.
    public string PurchaseBlock(Consumable item, bool immediate)
    {
        if (CurrentShop == null || CurrentShop.Opening != null ||
            CurrentShop.Find(new ShopOffer(Consumable: item)) < 0) return "Unavailable";
        if (Coins < item.Info().Price) return "Not enough coins";
        if (immediate && item.TargetSuit() != null) return "Requires a selected card in battle";
        if ((!immediate || item == Consumable.Orbit) && Consumables.Count >= ConsumableCatalog.Capacity)
            return "No free consumable slot";
        return null;
    }

    public bool TryBuy(Consumable item, bool immediate)
    {
        if (PurchaseBlock(item, immediate) != null) return false;
        if (immediate) ApplyConsumable(item);
        else Consumables.Add(item);
        Coins -= item.Info().Price;
        CurrentShop.MarkSold(CurrentShop.Find(new ShopOffer(Consumable: item)));
        return true;
    }

    public bool CanUse(int slot, Card target)
    {
        if (slot < 0 || slot >= Consumables.Count) return false;
        return Consumables[slot].TargetSuit() is not Suit suit ||
            (CurrentShop == null && target != null && target.Suit != suit);
    }

    public bool TryUse(int slot, List<Card> hand, List<Card> selected)
    {
        var target = selected.Count == 1 ? selected[0] : null;
        if (!CanUse(slot, target)) return false;
        var item = Consumables[slot];
        if (item.TargetSuit() is Suit suit)
        {
            int index = hand.IndexOf(target);
            if (index < 0) return false;
            hand[index] = selected[0] = target.WithSuit(suit);
        }
        Consumables.RemoveAt(slot);
        if (item.TargetSuit() == null) ApplyConsumable(item);
        return true;
    }

    private void ApplyConsumable(Consumable item)
    {
        switch (item)
        {
            case Consumable.Orbit: Consumables.Add(Consumable.Twins); break;
            case Consumable.Twins: PairUpgrades++; break;
            case Consumable.Beacon: HighCardUpgrades++; break;
            case Consumable.Scales: TwoPairUpgrades++; break;
            case Consumable.River: FlushUpgrades++; break;
            case Consumable.Arrow: StraightUpgrades++; break;
            default: throw new System.ArgumentOutOfRangeException(nameof(item));
        }
    }

    public bool TrySellConsumable(int slot)
    {
        if (slot < 0 || slot >= Consumables.Count) return false;
        Coins += Consumables[slot].Info().Resale;
        Consumables.RemoveAt(slot);
        return true;
    }
}
