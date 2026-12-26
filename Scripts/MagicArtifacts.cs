using System;
using System.Collections.Generic;
using System.Linq;

public static class MagicArtifacts
{
    public static ArtifactInfo MagicArtifactInfo(this Artifact item) => item switch
    {
        Artifact.Spellbook => new("Spellbook", 6, "+10 Mult per stored Spell", "+10", "225f53"),
        Artifact.ManaSurge => new("Mana Surge", 8, "25% chance to keep a used Spell if space remains", "25%", "216284"),
        Artifact.MagicMerchant => new("Magic Merchant", 6, "Gain 2 coins per Spell used", "+2", "85511d"),
        Artifact.Stargazer => new("Stargazer", 6, "+15 Mult per stored Constellation", "+15", "51448b"),
        Artifact.CosmicPower => new("Cosmic Power", 7, "+3 Mult per level above 1 of the played hand", "+3", "793c68"),
        Artifact.Supernova => new("Supernova", 8, "25% chance for +1 level per Constellation used", "25%", "85325d"),
        Artifact.ForbiddenTreasure => new("Forbidden Treasure", 7, "Gain 8 coins per Forbidden Magic used", "+8", "87374b"),
        Artifact.DarkProtection => new("Dark Protection", 10, "25% chance to prevent a Forbidden Magic penalty", "25%", "702342"),
        _ => null
    };
}

public partial class ScoreChallenge
{
    internal Func<int, int> MagicRoll { get; set; } = Random.Shared.Next;

    private int MagicSuccesses(Artifact item)
    {
        int successes = ActiveEffects().Count(effect => effect == item && MagicRoll(100) < 25);
        AddStat("Artifacts", item, "Activations", successes);
        return successes;
    }

    internal int MerchantCoins() => 2 * EffectCount(Artifact.MagicMerchant);

    private int MagicMult(Artifact item, string combination) => item switch
    {
        Artifact.Spellbook => 10 * Consumables.Count(c => c.IsSpell()),
        Artifact.Stargazer => 15 * Consumables.Count(c => !c.IsSpell()),
        Artifact.CosmicPower => 3 * (HandLevel(combination) - 1),
        _ => 0
    };

    internal string MagicStatus(Artifact? item)
    {
        if (item is Artifact.Spellbook or Artifact.Stargazer)
            return $"Current bonus: +{MagicMult(item.Value, null)} Mult";
        return null;
    }

    // Called only after a successful cast. Capture ownership before Summon adds a new Artifact.
    private void FinishCast(Consumable item, int? slot, ShopOffer choice = null, Deck drawPile = null)
    {
        Statistics?.Use(StatisticsIdentity.ConsumableCategory(item), item.ToString(), Number);
        CountConsumable(item, "Activations");
        RecordMagicActivation(MagicCardIdentity.Of(item));
        int previousCoins = Coins;
        int previousDeckSize = RunCards.Count;
        int previousArtifacts = Artifacts.Count;
        int previousConsumables = Consumables.Count - (slot.HasValue ? 1 : 0);
        if (slot.HasValue) Consumables.RemoveAt(slot.Value);
        if (!item.IsSpell())
        {
            string hand = item.Combination();
            int levels = ConstellationLevels(item) + MagicSuccesses(Artifact.Supernova);
            HandUpgrades[hand] = HandUpgrades.GetValueOrDefault(hand) + levels;
            AddStat("Constellations", item, "Hand levels granted", levels);
            CountStat("Constellations", item, $"Hand: {hand}");
            Resonate(hand);
            Grow(Artifact.Scholar);
            TrackStatisticsInventory();
            return;
        }

        Grow(Artifact.ArcaneMastery);
        int merchant = MerchantCoins();
        AddStat("Artifacts", Artifact.MagicMerchant, "Coins", merchant);
        bool keep = MagicSuccesses(Artifact.ManaSurge) > 0 || RollBlessing(Blessing.ArcaneEcho, 25);
        // Targeted Spells have already resolved, including Sacrifice and Essence changes.
        if (item.IsCreation()) CreateRewards(item, choice, drawPile);
        else if (item.IsEconomy() && item.Spell() == null) AddCoins(CoinGain(item));
        if (item != Consumable.Echoes) LastSpell = item;
        AddCoins(merchant);
        AddStat("Spells", item, "Coins gained", Math.Max(0, Coins - previousCoins));
        if (keep && Consumables.Count < ConsumableSlots)
            Consumables.Insert(slot ?? Consumables.Count, item);
        AddStat("Spells", item, "Cards generated", Math.Max(0, RunCards.Count - previousDeckSize));
        AddStat("Spells", item, "Artifacts generated", Math.Max(0, Artifacts.Count - previousArtifacts));
        AddStat("Spells", item, "Consumables generated / retained", Math.Max(0, Consumables.Count - previousConsumables));
        TrackStatisticsInventory();
    }
}
