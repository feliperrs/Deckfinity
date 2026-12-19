using System;
using System.Text.Json.Serialization;

public enum Blessing { ExtraPocket, AncientVault, MerchantsFavor, Bargain, DeepPockets, DarkPact, OpenMarket,
    SecondWind, FreshStart, ExpandedMind, ArcaneKnowledge, GoldenVictory,
    LuckyCoin, MerchantsCharm, TreasureHunter, Prosperity, RoyalTribute, Salvager, FreeTrade, PerfectVictory }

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
        Blessing.LuckyCoin => new("Lucky Coin", 10, "25% chance to earn 1 coin per play"),
        Blessing.MerchantsCharm => new("Merchant's Charm", 15, "25% off individual cards"),
        Blessing.TreasureHunter => new("Treasure Hunter", 12, "25% off packs"),
        Blessing.Prosperity => new("Prosperity", 15, "Win 1 coin per 5 held, up to 5 coins"),
        Blessing.RoyalTribute => new("Royal Tribute", 12, "+10 coins per boss victory"),
        Blessing.Salvager => new("Salvager", 10, "+1 coin per card sold"),
        Blessing.FreeTrade => new("Free Trade", 12, "First reroll in each shop is free"),
        Blessing.PerfectVictory => new("Perfect Victory", 15, "+5 coins for winning without discarding"),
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

    internal int RollLuckyCoin(Func<int, int> roll) =>
        Bonus(Blessing.LuckyCoin) > 0 && roll(100) < 25 ? 1 : 0;

    public int SalePrice(int resale) => resale + Bonus(Blessing.Salvager);

    private int VictoryBlessingCoins(bool usedDiscard) => !BlessingPurchased ? 0 : WorldBlessing switch
    {
        Blessing.GoldenVictory => 2,
        Blessing.Prosperity => Math.Clamp(Coins / 5, 0, 5),
        Blessing.RoyalTribute when Opponent.Category == "Boss" => 10,
        Blessing.PerfectVictory when !usedDiscard && DiscardActions == 0 => 5,
        _ => 0
    };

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
