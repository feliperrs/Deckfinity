using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public enum EconomyFamily { TreasureChest, Merchant, Recycler, Banker, Prospector, Scavenger, Investor, Gambler }

public record EconomyBonus(EconomyFamily Family, int Amount, ArtifactInfo Info);

public static class EconomyArtifacts
{
    private static readonly Dictionary<Artifact, EconomyBonus> Bonuses = Build();

    public static EconomyBonus EconomyEffect(this Artifact item) => Bonuses.GetValueOrDefault(item);

    private static Dictionary<Artifact, EconomyBonus> Build()
    {
        var bonuses = new Dictionary<Artifact, EconomyBonus>();
        void Add(EconomyFamily family, string name, string symbol, string color,
            Artifact[] items, int[] amounts, Func<int, string> describe)
        {
            string[] tiers = ["I", "II", "III"];
            for (int i = 0; i < items.Length; i++)
                bonuses.Add(items[i], new(family, amounts[i],
                    new($"{name} {tiers[i]}", 5 + 2 * i, describe(amounts[i]), symbol, color)));
        }

        Add(EconomyFamily.TreasureChest, "Treasure Chest", "★", "875029",
            [Artifact.TreasureChestI, Artifact.TreasureChestII, Artifact.TreasureChestIII], [3, 5, 8],
            n => $"+{n} coins on victory");
        Add(EconomyFamily.Merchant, "Merchant", "M", "245779",
            [Artifact.MerchantI, Artifact.MerchantII, Artifact.MerchantIII], [1, 2, 3],
            n => $"Victory: +{n} per unused play");
        Add(EconomyFamily.Recycler, "Recycler", "↻", "226555",
            [Artifact.RecyclerI, Artifact.RecyclerII, Artifact.RecyclerIII], [1, 2, 3],
            n => $"Victory: +{n} per unused discard");
        Add(EconomyFamily.Banker, "Banker", "$", "764977",
            [Artifact.BankerI, Artifact.BankerII, Artifact.BankerIII], [1, 2, 3],
            n => $"Victory: +{n} per 5 coins held (up to 25 held)");
        Add(EconomyFamily.Prospector, "Prospector", "◆", "735422",
            [Artifact.ProspectorI, Artifact.ProspectorII, Artifact.ProspectorIII], [10, 20, 30],
            n => $"{n}% for +1 coin per scoring activation");
        Add(EconomyFamily.Scavenger, "Scavenger", "S", "77413a",
            [Artifact.ScavengerI, Artifact.ScavengerII, Artifact.ScavengerIII], [10, 20, 30],
            n => $"{n}% for +1 coin per card discarded");
        Add(EconomyFamily.Investor, "Investor", "%", "215965",
            [Artifact.InvestorI, Artifact.InvestorII, Artifact.InvestorIII], [10, 20, 30],
            n => $"{n}% off shop products");
        Add(EconomyFamily.Gambler, "Gambler", "?", "653656",
            [Artifact.GamblerI, Artifact.GamblerII, Artifact.GamblerIII], [1, 2, 3],
            n => $"−{n} reroll cost");
        return bonuses;
    }
}

public partial class ScoreChallenge
{
    // Integer division counts complete groups of five. The Stone never spends coins.
    private static decimal StoneFactor(int coins) => 1m + (coins / 5) * 0.25m;

    internal string ArtifactStatus(Artifact? item, int purchasePrice = 0)
    {
        if (item == Artifact.ChaosOrb) return PlayEffects.OrbOdds;
        if (item != Artifact.PhilosophersStone)
            return CompositionStatus(item) ?? MagicStatus(item);

        if (purchasePrice > 0 && Coins >= purchasePrice)
            return FormattableString.Invariant($"After purchase: ×{StoneFactor(Coins - purchasePrice):0.##} Mult");
        return FormattableString.Invariant($"Current bonus: ×{StoneFactor(Coins):0.##} Mult");
    }

    private int EconomyTotal(EconomyFamily family) =>
        ActiveEffects().Sum(item => item.EconomyEffect() is { } bonus && bonus.Family == family ? bonus.Amount : 0);

    private int VictoryCoins(int plays, int discards)
    {
        int total = 0;
        foreach (var item in ActiveEffects())
        {
            if (item.EconomyEffect() is not { } bonus) continue;
            int amount = bonus.Family switch
            {
                EconomyFamily.TreasureChest => bonus.Amount,
                EconomyFamily.Merchant => bonus.Amount * plays,
                EconomyFamily.Recycler => bonus.Amount * discards,
                EconomyFamily.Banker => bonus.Amount * (Math.Min(25, Coins) / 5),
                _ => 0
            };
            total += amount;
            if (amount > 0) { CountStat("Artifacts", item, "Activations"); AddStat("Artifacts", item, "Coins", amount); }
        }
        return total;
    }

    // Each owned variant rolls independently, even if another already paid out.
    private int RollCoins(EconomyFamily family, Func<int, int> roll)
    {
        int coins = 0;
        foreach (var item in ActiveEffects())
            if (item.EconomyEffect() is { } bonus && bonus.Family == family && roll(100) < bonus.Amount)
                { coins++; CountStat("Artifacts", item, "Activations"); CountStat("Artifacts", item, "Coins"); }
        return coins;
    }

    internal int ProspectorCoins(Func<int, int> roll) => RollCoins(EconomyFamily.Prospector, roll);

    internal void ApplyScavenger(int discarded, Func<int, int> roll)
    {
        for (int i = 0; i < discarded; i++)
            AddCoins(RollCoins(EconomyFamily.Scavenger, roll));
    }

    public int CardPrice(int price) => ShopPrice(price, 25 * Bonus(Blessing.MerchantsCharm));
    public int PackPrice(int price) => ShopPrice(price, 25 * Bonus(Blessing.TreasureHunter));

    // Combine discounts before rounding to the nearest whole coin, with ties up.
    public int ShopPrice(int price, int discount = 0)
    {
        int percent = 100 - discount - EconomyTotal(EconomyFamily.Investor);
        percent += 25 * EffectCount(Artifact.ForbiddenKnowledge);
        return Math.Max(1, (price * percent + 50) / 100);
    }

    [JsonIgnore] public int EffectiveRerollPrice => CurrentShop is { HasRerolled: false } && Bonus(Blessing.FreeTrade) > 0
        ? 0 : Math.Max(0, RerollPrice - EconomyTotal(EconomyFamily.Gambler) - DeckSkillTree.RerollDiscount(ActiveDeck.Skills) - PassiveSkillTree.RerollDiscount(PassiveSkills) - DeckCatalog.RerollDiscount(ActiveDeck.Kind));
}
