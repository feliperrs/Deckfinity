using System;
using System.Text.Json.Serialization;

public enum Blessing { ExtraPocket, AncientVault, MerchantsFavor, Bargain, DeepPockets, DarkPact, OpenMarket,
    SecondWind, FreshStart, ExpandedMind, ArcaneKnowledge, GoldenVictory }

public record BlessingInfo(string Name, int Price, string Effect);

public static class BlessingCatalog
{
    public static BlessingInfo Info(this Blessing item) => item switch
    {
        Blessing.ExtraPocket => new("Extra Pocket", 10, "+1 consumable slot"),
        Blessing.AncientVault => new("Ancient Vault", 15, "+1 Artifact slot"),
        Blessing.MerchantsFavor => new("Merchant's Favor", 12, "+1 individual card offer"),
        Blessing.Bargain => new("Bargain", 10, "Rerolls cost 2 fewer coins"),
        Blessing.DeepPockets => new("Deep Pockets", 15, "+1 pack offer"),
        Blessing.DarkPact => new("Dark Pact", 10, "Rare Forbidden Magic offers"),
        Blessing.OpenMarket => new("Open Market", 10, "Unlock playing card offers"),
        Blessing.SecondWind => new("Second Wind", 15, "+1 play per battle"),
        Blessing.FreshStart => new("Fresh Start", 10, "+1 discard per battle"),
        Blessing.ExpandedMind => new("Expanded Mind", 15, "+1 hand size"),
        Blessing.ArcaneKnowledge => new("Arcane Knowledge", 15, "+1 level to all poker hands"),
        Blessing.GoldenVictory => new("Golden Victory", 10, "+2 coins per victory"),
        _ => throw new ArgumentOutOfRangeException(nameof(item))
    };
}

public partial class ScoreChallenge
{
    // One world per run until branching worlds are available.
    [JsonInclude] public Blessing WorldBlessing { get; private set; } =
        Random.Shared.GetItems(Enum.GetValues<Blessing>(), 1)[0];
    [JsonInclude] public bool BlessingPurchased { get; private set; }

    private int Bonus(Blessing item) => BlessingPurchased && WorldBlessing == item ? 1 : 0;
    [JsonIgnore] public int ConsumableSlots => ConsumableCatalog.Capacity + Bonus(Blessing.ExtraPocket);
    [JsonIgnore] public int OfferSlots => Shop.SlotCount + Bonus(Blessing.MerchantsFavor);
    [JsonIgnore] public int PackSlots => Shop.PackCount + Bonus(Blessing.DeepPockets);
    [JsonIgnore] public int StartingRerollPrice => 5 - 2 * Bonus(Blessing.Bargain);

    public bool TryBuyBlessing()
    {
        if (CurrentShop == null || CurrentShop.Opening != null || BlessingPurchased) return false;
        int price = ShopPrice(WorldBlessing.Info().Price);
        if (Coins < price) return false;
        Coins -= price;
        BlessingPurchased = true;
        Grow(Artifact.DivineFavor);
        if (WorldBlessing == Blessing.Bargain) RerollPrice -= 2;
        if (WorldBlessing == Blessing.MerchantsFavor) CurrentShop.AddOffer(Artifacts);
        if (WorldBlessing == Blessing.DeepPockets) CurrentShop.AddPack();
        return true;
    }
}
