using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public enum Blessing { ExtraPocket, AncientVault, MerchantsFavor, Bargain, DeepPockets, DarkPact, OpenMarket,
    SecondWind, FreshStart, ExpandedMind, ArcaneKnowledge, GoldenVictory,
    LuckyCoin, MerchantsCharm, TreasureHunter, Prosperity, RoyalTribute, Salvager, FreeTrade, PerfectVictory,
    ArcaneEcho, StarResonance, DarkProtection, Spellbook, CelestialGift, DivineSelection,
    DoubleFortune, RunicMastery, EnchantedInk, WiderGrasp }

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
        Blessing.ArcaneEcho => new("Arcane Echo", 15, "25% chance to keep a used Spell if space remains"),
        Blessing.StarResonance => new("Star Resonance", 15, "Constellations give +1 level to another random hand"),
        Blessing.DarkProtection => new("Dark Protection", 15, "50% chance to avoid Forbidden Magic penalties"),
        Blessing.Spellbook => new("Spellbook", 12, "Gain a random Spell on victory if space remains"),
        Blessing.CelestialGift => new("Celestial Gift", 12, "Gain a random Constellation on victory if space remains"),
        Blessing.DivineSelection => new("Divine Selection", 15, "+1 card offered in every pack"),
        Blessing.DoubleFortune => new("Double Fortune", 15, "20% chance for an extra pick if space remains"),
        Blessing.RunicMastery => new("Runic Mastery", 12, "25% chance for a Rune on new playing cards"),
        Blessing.EnchantedInk => new("Enchanted Ink", 12, "25% chance for an Enhancement on new playing cards"),
        Blessing.WiderGrasp => new("Wider Grasp", 10, "Discard up to 6 cards per action"),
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

    [JsonIgnore] public int DiscardCardLimit => 5 + Bonus(Blessing.WiderGrasp);

    private bool RollBlessing(Blessing blessing, int percent) =>
        Bonus(blessing) > 0 && MagicRoll(100) < percent;

    private Consumable? GrantVictoryCard()
    {
        if (!BlessingPurchased || Consumables.Count >= ConsumableSlots ||
            WorldBlessing is not (Blessing.Spellbook or Blessing.CelestialGift)) return null;
        bool spells = WorldBlessing == Blessing.Spellbook;
        var pool = Enum.GetValues<Consumable>().Where(item => item.IsSpell() == spells && item.IncludeInRoll()).ToArray();
        var gift = pool[MagicRoll(pool.Length)];
        Consumables.Add(gift);
        return gift;
    }

    private void Resonate(string upgraded)
    {
        if (Bonus(Blessing.StarResonance) == 0) return;
        var others = ConsumableCatalog.Constellations().Where(c => c.Tier() == 1)
            .Select(c => c.Combination()).Where(hand => hand != upgraded).ToArray();
        var hand = others[MagicRoll(others.Length)];
        HandUpgrades[hand] = HandUpgrades.GetValueOrDefault(hand) + 1;
    }

    // Only new acquisitions can roll a modifier. Never replace an existing one.
    private PlayingCard AcquirePlayingCard(PlayingCard card)
    {
        if (card.Rune == Rune.None && RollBlessing(Blessing.RunicMastery, 25))
            card = card with { Rune = (Rune)(1 + MagicRoll(Enum.GetValues<Rune>().Length - 1)) };
        if (!card.Enhancements.Full && RollBlessing(Blessing.EnchantedInk, 25))
        {
            var choices = Enum.GetValues<Enhancement>().Where(e => e != Enhancement.None && card.Enhancements.CanReceive(e)).ToArray();
            card = card with { Enhancements = card.Enhancements.Apply(choices[MagicRoll(choices.Length)], null) };
        }
        RunCards.Add(card);
        return card;
    }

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
