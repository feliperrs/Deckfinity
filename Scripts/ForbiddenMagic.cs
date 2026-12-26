using System;
using System.Linq;
using System.Text.Json.Serialization;

public enum ForbiddenMagic { Frenzy, Oblivion, Eclipse, Tribute, Rift, Radiance, Phantom, Mirage, AbyssalPact,
    BloodMoon, DarkOffering, SoulHarvest, ForbiddenLibrary, DemonicPact, ShadowPocket,
    ChaosRitual, RunicCurse, DarkResurrection, EternalHunger, AbyssalWealth,
    BloodContract, VoidExchange, CelestialCollapse, ShadowClone, ForbiddenForge, CursedGold,
    SoulExchange, AstralSacrifice, EternalDarkness, Apocalypse }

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
        ForbiddenMagic.BloodContract => new("♦", "+8 multiplier, −2 plays", Plays: -2, Multiplier: 8),
        ForbiddenMagic.VoidExchange => new("◉", "Gain 2 random Artifacts. Lose 1 owned Artifact."),
        ForbiddenMagic.CelestialCollapse => new("✦", "+10 levels to 1 hand. Two others lose 1 level."),
        ForbiddenMagic.ShadowClone => new("♊", "Copy 5 random cards. −1 discard", Discards: -1),
        ForbiddenMagic.ForbiddenForge => new("♜", "+1 Enhancement slot on 3 cards. −1 hand size", HandSize: -1),
        ForbiddenMagic.CursedGold => new("☀", "Give 5 cards Golden. −1 play", Plays: -1),
        ForbiddenMagic.SoulExchange => new("♠", "+40 coins, −1 Artifact slot"),
        ForbiddenMagic.AstralSacrifice => new("★", "Gain 2 tier III Constellations. Lose half your coins."),
        ForbiddenMagic.EternalDarkness => new("☾", "+100 hand bonus, −2 discards", Discards: -2, Bonus: 100),
        ForbiddenMagic.Apocalypse => new("✸", "+10 mult, +100 bonus. −1 play, −1 discard, −2 hand size", Plays: -1, Discards: -1, HandSize: -2, Bonus: 100, Multiplier: 10),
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
            case ForbiddenMagic.VoidExchange:
                if (Artifacts.Count == 0 || SummonPool().Length < 2)
                    return "Requires an owned Artifact and two available rewards.";
                // A protected sacrifice or an Abyssal sacrifice frees no space.
                bool needsTwo = EffectCount(Artifact.DarkProtection) > 0 || Bonus(Blessing.DarkProtection) > 0
                    || SlotEssences.ContainsValue(ArtifactEssence.Abyssal);
                int required = needsTwo ? 2 : 1;
                if (ArtifactSlots - Artifacts.Count < required)
                    return needsTwo ? "Requires two free Artifact slots." : "Requires a free Artifact slot.";
                break;
            case ForbiddenMagic.ShadowClone when RunCards.Count < 5:
                return "Requires five cards to copy.";
            case ForbiddenMagic.ForbiddenForge when RunCards.Count(c => c.Enhancements.Capacity < 3) < 3:
                return "Requires three cards below the Enhancement slot limit.";
            case ForbiddenMagic.CursedGold when RunCards.Count(c => !c.Enhancements.Full) < 5:
                return "Requires five cards with free Enhancement slots.";
            case ForbiddenMagic.SoulExchange when PermanentArtifactSlots <= 1 || Artifacts.Count >= ArtifactSlots:
                return "Requires a free slot and at least two permanent Artifact slots.";
            case ForbiddenMagic.AstralSacrifice when ConsumableSlots - Consumables.Count < 2:
                return "Requires two free consumable slots.";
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
        CountStat("Forbidden Magic", item, "Purchased");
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

    private void ExchangeArtifacts(bool protectedCast)
    {
        // Select both rewards before removing anything so the sacrifice cannot return.
        var pool = SummonPool();
        var rewards = CardRarityCatalog.Draw(pool, 2, CardRarityCatalog.Info);
        if (!protectedCast)
        {
            int index = MagicRoll(Artifacts.Count);
            LastEssenceCast = $"Lost {Artifacts[index].Info().Name}";
            RemoveArtifactAt(index);
        }
        Artifacts.AddRange(rewards);
    }

    private void CollapseStars(bool protectedCast)
    {
        var hands = ConsumableCatalog.Constellations().Where(c => c.Tier() == 1)
            .Select(c => c.Combination()).ToArray();
        Random.Shared.Shuffle(hands);
        string winner = hands[0];
        HandUpgrades.TryGetValue(winner, out int current);
        HandUpgrades[winner] = current + 10;
        LastEssenceCast = $"{winner} +10 levels";
        if (protectedCast) return;
        foreach (string hand in hands.Skip(1).Where(h => HandLevel(h) > 1).Take(2))
        {
            HandUpgrades.TryGetValue(hand, out int previous);
            HandUpgrades[hand] = previous - 1;
        }
    }

    private void ApplyMagic(ForbiddenMagic item)
    {
        Statistics?.Use("Forbidden Magic", item.ToString(), Number);
        CountStat("Forbidden Magic", item, "Activations");
        RecordMagicActivation(MagicCardIdentity.Of(item));
        int coinsBefore = Coins;
        int cardsBefore = RunCards.Count, artifactsBefore = Artifacts.Count, itemsBefore = Consumables.Count;
        int playsBefore = MaxPlays, discardsBefore = MaxDiscards, handBefore = HandSize;
        int levelsBefore = HandUpgrades.Values.Sum();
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
        int treasure = 8 * EffectCount(Artifact.ForbiddenTreasure);
        AddCoins(treasure);
        AddStat("Artifacts", Artifact.ForbiddenTreasure, "Coins", treasure);
        bool protectedCast = MagicSuccesses(Artifact.DarkProtection) > 0 || RollBlessing(Blessing.DarkProtection, 50);
        if (protectedCast) CountStat("Forbidden Magic", item, "Protected casts");
        if (effect.Targets > 0) AddStat("Forbidden Magic", item, "Cards targeted", effect.Targets);
        switch (item)
        {
            case ForbiddenMagic.VoidExchange:
                ExchangeArtifacts(protectedCast);
                break;
            case ForbiddenMagic.CelestialCollapse:
                CollapseStars(protectedCast);
                break;
            case ForbiddenMagic.ShadowClone:
                foreach (int i in PickCards(_ => true, 5)) AcquirePlayingCard(RunCards[i]);
                break;
            case ForbiddenMagic.ForbiddenForge:
                foreach (int i in PickCards(c => c.Enhancements.Capacity < 3, 3))
                {
                    var slots = RunCards[i].Enhancements;
                    RunCards[i] = RunCards[i] with { Enhancements = slots with { ExtraSlots = slots.ExtraSlots + 1 } };
                }
                break;
            case ForbiddenMagic.CursedGold:
                foreach (int i in PickCards(c => !c.Enhancements.Full, 5))
                    RunCards[i] = Enhance(RunCards[i], Enhancement.Golden, 100);
                break;
            case ForbiddenMagic.SoulExchange:
                AddCoins(40);
                if (!protectedCast) MagicArtifactSlots--;
                break;
            case ForbiddenMagic.AstralSacrifice:
                var stars = ConsumableCatalog.Constellations().Where(c => c.Tier() == 3).ToArray();
                Consumables.AddRange(CardRarityCatalog.Draw(stars, 2, CardRarityCatalog.Info));
                if (!protectedCast) AddCoins(-(Coins / 2));
                break;
            case ForbiddenMagic.SoulHarvest:
                AddCoins(25);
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
                if (!protectedCast) AddCoins(-Coins);
                break;
            case ForbiddenMagic.AbyssalWealth:
                AddCoins(Math.Min(Coins, 50));
                if (!protectedCast) MagicConsumableSlots--;
                break;
        }
        int Change(int amount) => protectedCast ? Math.Max(0, amount) : amount;
        MaxPlays = Math.Max(1, MaxPlays + Change(effect.Plays));
        MaxDiscards = Math.Max(1, MaxDiscards + Change(effect.Discards));
        HandSize = Math.Max(1, HandSize + Change(effect.HandSize));
        MagicBonus += effect.Bonus;
        MagicMultiplier += effect.Multiplier;
        AddStat("Forbidden Magic", item, "Points granted", new System.Numerics.BigInteger(Math.Max(0, effect.Bonus)));
        AddStat("Forbidden Magic", item, "Coins gained", Math.Max(0, Coins - coinsBefore));
        AddStat("Forbidden Magic", item, "Coins lost", Math.Max(0, coinsBefore - Coins));
        void Delta(string label, int value)
        {
            if (value > 0) AddStat("Forbidden Magic", item, $"{label} gained", value);
            else if (value < 0) AddStat("Forbidden Magic", item, $"{label} lost", -(long)value);
        }
        Delta("Cards", RunCards.Count - cardsBefore);
        Delta("Artifacts", Artifacts.Count - artifactsBefore);
        Delta("Consumables", Consumables.Count - itemsBefore);
        Delta("Plays", MaxPlays - playsBefore);
        Delta("Discards", MaxDiscards - discardsBefore);
        Delta("Hand size", HandSize - handBefore);
        Delta("Hand levels", HandUpgrades.Values.Sum() - levelsBefore);
        TrackStatisticsInventory();
    }
}
