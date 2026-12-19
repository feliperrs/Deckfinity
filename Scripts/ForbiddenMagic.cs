using System;
using System.Linq;
using System.Text.Json.Serialization;

public enum ForbiddenMagic { Frenzy, Oblivion, Eclipse, Tribute, Rift, Radiance, Phantom, Mirage, AbyssalPact,
    BloodMoon, DarkOffering, SoulHarvest, ForbiddenLibrary, DemonicPact, ShadowPocket,
    ChaosRitual, RunicCurse, DarkResurrection, EternalHunger, AbyssalWealth }

public record MagicInfo(string Symbol, string Effect, int Plays = 0, int Discards = 0,
    int HandSize = 0, int Bonus = 0, int Multiplier = 0, Essence Finish = Essence.None, int Targets = 0);

public static class MagicCatalog
{
    public const int Price = 6;
    public const int OfferPercent = 5;

    public static string DisplayName(this ForbiddenMagic item) =>
        System.Text.RegularExpressions.Regex.Replace(item.ToString(), "(?<!^)[A-Z]", " $0");

    public static MagicInfo Info(this ForbiddenMagic item) => item switch
    {
        ForbiddenMagic.Frenzy => new("✷", "+2 plays, −1 discard", Plays: 2, Discards: -1),
        ForbiddenMagic.Oblivion => new("☽", "+3 discards, −1 play", Plays: -1, Discards: 3),
        ForbiddenMagic.Eclipse => new("◉", "+2 multiplier, −1 hand size", HandSize: -1, Multiplier: 2),
        ForbiddenMagic.Tribute => new("♜", "+20 hand bonus, −1 discard", Discards: -1, Bonus: 20),
        ForbiddenMagic.Rift => new("✦", "+1 hand size, −1 play", HandSize: 1, Plays: -1),
        ForbiddenMagic.Radiance => new("☀", "Radiant on 3 random cards. −1 discard", Discards: -1, Finish: Essence.Radiant, Targets: 3),
        ForbiddenMagic.Phantom => new("☽", "Ethereal on 2 random cards. −1 play", Plays: -1, Finish: Essence.Ethereal, Targets: 2),
        ForbiddenMagic.Mirage => new("◇", "Iridescent on 2 random cards. −1 hand size", HandSize: -1, Finish: Essence.Iridescent, Targets: 2),
        ForbiddenMagic.AbyssalPact => new("◉", "Abyssal on 1 random Artifact. −1 hand size", HandSize: -1),
        ForbiddenMagic.BloodMoon => new("☾", "+4 multiplier, −1 play", Plays: -1, Multiplier: 4),
        ForbiddenMagic.DarkOffering => new("♠", "+50 hand bonus, −1 discard", Discards: -1, Bonus: 50),
        ForbiddenMagic.SoulHarvest => new("♆", "+25 coins. Destroy 3 random cards."),
        ForbiddenMagic.ForbiddenLibrary => new("★", "+2 levels to all hands, −1 hand size", HandSize: -1),
        ForbiddenMagic.DemonicPact => new("♛", "+1 Artifact slot, −1 play", Plays: -1),
        ForbiddenMagic.ShadowPocket => new("✧", "+2 consumable slots, −1 hand size", HandSize: -1),
        ForbiddenMagic.ChaosRitual => new("✸", "Enhance 5 random cards. Destroy 2 others."),
        ForbiddenMagic.RunicCurse => new("◈", "Rune 4 random cards. −1 discard", Discards: -1),
        ForbiddenMagic.DarkResurrection => new("♜", "Copy 1 random Artifact. Lose all coins."),
        ForbiddenMagic.EternalHunger => new("∞", "+2 hand size, −1 play and −1 discard", HandSize: 2, Plays: -1, Discards: -1),
        ForbiddenMagic.AbyssalWealth => new("♦", "Double coins (max +50). −1 consumable slot."),
        _ => throw new ArgumentOutOfRangeException(nameof(item))
    };
}

public partial class ScoreChallenge
{
    [JsonInclude] public int MagicArtifactSlots { get; private set; }
    [JsonInclude] public int MagicConsumableSlots { get; private set; }
    [JsonInclude] public int MagicBonus { get; private set; }
    [JsonInclude] public int MagicMultiplier { get; private set; }
    [JsonIgnore] public bool MagicUnlocked => BlessingPurchased && WorldBlessing == Blessing.DarkPact;
    [JsonIgnore] public string LastEssenceCast { get; private set; }

    public ScorePreview BaseHandScore(System.Collections.Generic.IReadOnlyList<Card> cards)
        => BaseHandScore(cards, Rules, out _, out _);

    internal ScorePreview BaseHandScore(System.Collections.Generic.IReadOnlyList<Card> cards,
        HandRules rules, out System.Collections.Generic.HashSet<string> patterns, out Card[] scoringCards)
    {
        return ApplyHandUpgrades(ScoreCalculator.Calculate(cards, rules, out patterns, out scoringCards));
    }

    private ScorePreview ApplyHandUpgrades(ScorePreview score)
    {
        score = WithConstellations(score);
        if (score.Multiplier == 0) return score;
        return score with { HandBonus = score.HandBonus + MagicBonus, Multiplier = score.Multiplier + MagicMultiplier };
    }

    public string MagicBlock(ForbiddenMagic item)
    {
        switch (item)
        {
            case ForbiddenMagic.SoulHarvest when RunCards.Count < 4:
                return "Requires 4 cards to leave at least one survivor.";
            case ForbiddenMagic.ChaosRitual when RunCards.Count < 7 || RunCards.Count(c => !c.Enhancements.Full) < 5:
                return "Requires 5 cards with room for an Enhancement and 2 others.";
            case ForbiddenMagic.RunicCurse when RunCards.Count(c => c.Rune == Rune.None) < 4:
                return "Requires 4 cards without Runes.";
            case ForbiddenMagic.DarkResurrection when Artifacts.Count == 0 || Artifacts.Count >= ArtifactSlots:
                return "Requires an owned Artifact and a free Artifact slot.";
            case ForbiddenMagic.AbyssalWealth when ConsumableSlots <= 1 || Consumables.Count >= ConsumableSlots:
                return "Requires at least 2 consumable slots, including one empty slot.";
        }
        if (item == ForbiddenMagic.AbyssalPact && !Enumerable.Range(0, Artifacts.Count).Any(i => EssenceAt(i) == ArtifactEssence.None))
            return "Requires an Artifact without an Essence.";
        int count = item.Info().Targets;
        return count > 0 && RunCards.Count(c => c.Essence == Essence.None) < count
            ? $"Requires {count} cards without an Essence." : null;
    }

    public bool CanBuyMagic(ForbiddenMagic item) =>
        MagicUnlocked && CurrentShop != null && CurrentShop.Opening == null &&
        Coins >= CardPrice(MagicCatalog.Price) && CurrentShop.Find(new ShopOffer(Magic: item)) >= 0 && MagicBlock(item) == null;

    public bool TryBuyMagic(ForbiddenMagic item)
    {
        if (!CanBuyMagic(item)) return false;
        CurrentShop.MarkSold(CurrentShop.Find(new ShopOffer(Magic: item)));
        PayForPurchase(CardPrice(MagicCatalog.Price));
        ApplyMagic(item);
        return true;
    }

    private int[] PickCards(Func<PlayingCard, bool> eligible, int count)
    {
        var indices = Enumerable.Range(0, RunCards.Count).Where(i => eligible(RunCards[i])).ToArray();
        Random.Shared.Shuffle(indices);
        return indices.Take(count).ToArray();
    }

    private void DestroyRandomCards(int count, int[] spared)
    {
        var pool = Enumerable.Range(0, RunCards.Count).Except(spared).ToArray();
        Random.Shared.Shuffle(pool);
        foreach (int index in pool.Take(count).OrderDescending()) RunCards.RemoveAt(index);
        Grow(Artifact.Executioner, count);
    }

    private void ApplyMagic(ForbiddenMagic item)
    {
        var effect = item.Info();
        LastEssenceCast = null;
        if (effect.Targets > 0)
        {
            // Shuffle indices so identical copies are distinct and no copy is picked twice.
            var chosen = PickCards(c => c.Essence == Essence.None, effect.Targets);
            foreach (int i in chosen)
                RunCards[i] = RunCards[i] with { Essence = effect.Finish };
            LastEssenceCast = $"{effect.Finish} · " + string.Join(" ", chosen.Select(i => RunCards[i].ShortName()));
        }
        else if (item == ForbiddenMagic.AbyssalPact)
        {
            var eligible = Enumerable.Range(0, Artifacts.Count).Where(i => EssenceAt(i) == ArtifactEssence.None).ToArray();
            int target = eligible[MagicRoll(eligible.Length)];
            SetEssenceAt(target, ArtifactEssence.Abyssal);
            LastEssenceCast = $"Abyssal · {Artifacts[target].Info().Name}";
        }
        Grow(Artifact.DarkGrimoire);
        Coins += 8 * EffectCount(Artifact.ForbiddenTreasure);
        bool protectedCast = MagicSuccesses(Artifact.DarkProtection) > 0 || RollBlessing(Blessing.DarkProtection, 50);
        switch (item)
        {
            case ForbiddenMagic.SoulHarvest:
                Coins += 25;
                if (!protectedCast) DestroyRandomCards(3, []);
                break;
            case ForbiddenMagic.ForbiddenLibrary:
                foreach (var star in ConsumableCatalog.Constellations().Where(c => c.Tier() == 1))
                {
                    var hand = star.Combination();
                    HandUpgrades.TryGetValue(hand, out int levels);
                    HandUpgrades[hand] = levels + 2;
                }
                break;
            case ForbiddenMagic.DemonicPact:
                MagicArtifactSlots++;
                break;
            case ForbiddenMagic.ShadowPocket:
                MagicConsumableSlots += 2;
                break;
            case ForbiddenMagic.ChaosRitual:
                var chosen = PickCards(c => !c.Enhancements.Full, 5);
                foreach (int i in chosen) RunCards[i] = Enhance(RunCards[i], Enhancement.None, 100);
                if (!protectedCast) DestroyRandomCards(2, chosen);
                break;
            case ForbiddenMagic.RunicCurse:
                foreach (int i in PickCards(c => c.Rune == Rune.None, 4))
                    RunCards[i] = RunCards[i] with { Rune = (Rune)(1 + MagicRoll(Enum.GetValues<Rune>().Length - 1)) };
                break;
            case ForbiddenMagic.DarkResurrection:
                int source = MagicRoll(Artifacts.Count);
                var copy = Artifacts[source];
                Artifacts.Add(copy);
                if (EssenceAt(source) != ArtifactEssence.None) SetEssenceAt(Artifacts.Count - 1, EssenceAt(source));
                LastEssenceCast = $"Duplicated {copy.Info().Name}";
                if (!protectedCast) Coins = 0;
                break;
            case ForbiddenMagic.AbyssalWealth:
                Coins += Math.Min(Coins, 50);
                if (!protectedCast) MagicConsumableSlots--;
                break;
        }
        int Change(int amount) => protectedCast ? Math.Max(0, amount) : amount;
        MaxPlays = Math.Max(1, MaxPlays + Change(effect.Plays));
        MaxDiscards = Math.Max(1, MaxDiscards + Change(effect.Discards));
        HandSize = Math.Max(1, HandSize + Change(effect.HandSize));
        MagicBonus += effect.Bonus;
        MagicMultiplier += effect.Multiplier;
    }
}
