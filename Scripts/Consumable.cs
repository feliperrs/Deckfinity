using System.Collections.Generic;
using System.Text.Json.Serialization;

public enum Consumable { Rose, Orbit, Twins, Beacon, Clover, Ruby, Shade, Scales, River, Arrow, Trinity, Hearth, Fortress, Comet, Sovereign }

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

    public static string Combination(this Consumable item) => item switch
    {
        Consumable.Beacon => "High Card",
        Consumable.Twins => "Pair",
        Consumable.Scales => "Two Pair",
        Consumable.Trinity => "Three of a Kind",
        Consumable.Arrow => "Straight",
        Consumable.River => "Flush",
        Consumable.Hearth => "Full House",
        Consumable.Fortress => "Four of a Kind",
        Consumable.Comet => "Straight Flush",
        Consumable.Sovereign => "Royal Flush",
        _ => throw new System.ArgumentOutOfRangeException(nameof(item))
    };
    public static ConsumableInfo Info(this Consumable item) => item switch
    {
        Consumable.Rose => new(3, "Turn one selected card into\na Heart for this battle."),
        Consumable.Clover => new(3, "Turn one selected card into\na Club for this battle."),
        Consumable.Ruby => new(3, "Turn one selected card into\na Diamond for this battle."),
        Consumable.Shade => new(3, "Turn one selected card into\na Spade for this battle."),
        Consumable.Orbit => new(4, "Create and store one\nTwins Constellation."),
        _ => new(item == Consumable.Beacon ? 3 : 4,
            $"{item.Combination()} +1 level\n+{ScoreChallenge.BonusPerLevel} bonus, +{ScoreChallenge.MultiplierPerLevel} multiplier")
    };
}

public partial class ScoreChallenge : IJsonOnDeserialized
{
    public const int BonusPerLevel = 5;
    public const int MultiplierPerLevel = 1;
    private const int StartingLevel = 1;

    [JsonInclude] internal List<Consumable> Consumables { get; private set; } = new();
    [JsonInclude] internal Dictionary<string, int> HandUpgrades { get; private set; } = new();

    // Import the five counters from saves through v0.0.39 once.
    [JsonInclude, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] internal int PairUpgrades { get; set; }
    [JsonInclude, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] internal int HighCardUpgrades { get; set; }
    [JsonInclude, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] internal int TwoPairUpgrades { get; set; }
    [JsonInclude, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] internal int FlushUpgrades { get; set; }
    [JsonInclude, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] internal int StraightUpgrades { get; set; }

    void IJsonOnDeserialized.OnDeserialized()
    {
        HandUpgrades ??= new();
        void Import(string hand, int count)
        {
            if (count > 0) HandUpgrades.TryAdd(hand, count);
        }
        Import("Pair", PairUpgrades);
        Import("High Card", HighCardUpgrades);
        Import("Two Pair", TwoPairUpgrades);
        Import("Flush", FlushUpgrades);
        Import("Straight", StraightUpgrades);
        PairUpgrades = HighCardUpgrades = TwoPairUpgrades = FlushUpgrades = StraightUpgrades = 0;
    }

    public int HandLevel(string hand) => StartingLevel + HandUpgrades.GetValueOrDefault(hand);

    public ScorePreview WithConstellations(ScorePreview score)
    {
        int increases = HandLevel(score.Combination) - 1;
        return score with
        {
            HandBonus = score.HandBonus + BonusPerLevel * increases,
            Multiplier = score.Multiplier + MultiplierPerLevel * increases
        };
    }
    // A stored Orbit frees its own slot. Buy & Use must find an empty slot first.
    public string PurchaseBlock(Consumable item, bool immediate)
    {
        if (CurrentShop == null || CurrentShop.Opening != null ||
            CurrentShop.Find(new ShopOffer(Consumable: item)) < 0) return "Unavailable";
        if (Coins < item.Info().Price) return "Not enough coins";
        if (immediate && item.TargetSuit() != null) return "Requires a selected card in battle";
        if ((!immediate || item == Consumable.Orbit) && Consumables.Count >= ConsumableSlots)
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
        if (item == Consumable.Orbit)
        {
            Consumables.Add(Consumable.Twins);
            return;
        }

        string hand = item.Combination();
        HandUpgrades[hand] = HandUpgrades.GetValueOrDefault(hand) + 1;
    }
    public bool TrySellConsumable(int slot)
    {
        if (slot < 0 || slot >= Consumables.Count) return false;
        Coins += Consumables[slot].Info().Resale;
        Consumables.RemoveAt(slot);
        return true;
    }
}
