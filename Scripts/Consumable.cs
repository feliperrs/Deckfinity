using System.Collections.Generic;
using System.Text.Json.Serialization;

public enum Consumable { Rose, Orbit, Twins, Beacon, Clover, Ruby, Shade, Scales, River, Arrow, Trinity, Hearth, Fortress, Comet, Sovereign,
    RoseII, RoseIII, CloverII, CloverIII, RubyII, RubyIII, ShadeII, ShadeIII,
    Rise, Leap, Ascend, Void, VoidII, VoidIII, Duplicate,
    Fortune, Treasure, Prosperity, Sacrifice, Conjure, Stargaze, Summon, Alchemy, Empower, Infuse, Gild, Forge,
    Crystallize, Charm, Prismatic, Mint, Scribe, Enlighten, Resonate,
    Transmute, Illuminate, Ascension, Refraction, Abyss,
    // Append new values to preserve the numeric IDs in existing saves.
    BeaconII, TwinsII, ScalesII, TrinityII, ArrowII, RiverII, HearthII, FortressII, CometII, SovereignII,
    BeaconIII, TwinsIII, ScalesIII, TrinityIII, ArrowIII, RiverIII, HearthIII, FortressIII, CometIII, SovereignIII,
    Decline, Descent, Plunge, Mirror, Refashion, Exchange, Rebirth, Impersonate, RoyalBlood, Supremacy,
    SecondWind, FreshStart, Expansion, Overload, Amplify, Surge, Rewind, Foresight, Reshuffle, LastStand,
    Reinforce, Enchant, Replicate, Reforge, Inscription, Engrave, Rewrite, Reflection, Distortion, Awakening,
    Echoes, Divination, Discovery, MidasTouch, BloodRitual, Genesis }

public record ConsumableInfo(int Price, string Description)
{
    public int Resale => System.Math.Max(1, Price / 2);
}

public static class ConsumableCatalog
{
    public const int Capacity = 2;

    public static CardSpell? Spell(this Consumable item) => item switch
    {
        Consumable.Rose => new(1, Suit.Hearts),
        Consumable.RoseII => new(2, Suit.Hearts),
        Consumable.RoseIII => new(3, Suit.Hearts),
        Consumable.Clover => new(1, Suit.Clubs),
        Consumable.CloverII => new(2, Suit.Clubs),
        Consumable.CloverIII => new(3, Suit.Clubs),
        Consumable.Ruby => new(1, Suit.Diamonds),
        Consumable.RubyII => new(2, Suit.Diamonds),
        Consumable.RubyIII => new(3, Suit.Diamonds),
        Consumable.Shade => new(1, Suit.Spades),
        Consumable.ShadeII => new(2, Suit.Spades),
        Consumable.ShadeIII => new(3, Suit.Spades),
        Consumable.Rise => new(2, Steps: 1),
        Consumable.Leap => new(2, Steps: 2),
        Consumable.Ascend => new(1, Steps: 3),
        Consumable.Void => new(1),
        Consumable.VoidII => new(2),
        Consumable.VoidIII => new(3),
        Consumable.Duplicate => new(1, Duplicates: true),
        Consumable.Sacrifice => new(1),
        Consumable.Empower => new(1, Effect: Enhancement.Empowered),
        Consumable.Infuse => new(1, Effect: Enhancement.Arcane),
        Consumable.Gild => new(1, Effect: Enhancement.Golden),
        Consumable.Forge => new(1, Effect: Enhancement.Steel),
        Consumable.Crystallize => new(1, Effect: Enhancement.Crystal),
        Consumable.Charm => new(1, Effect: Enhancement.Lucky),
        Consumable.Prismatic => new(1, Effect: Enhancement.Wild),
        Consumable.Mint => new(1, Mark: Rune.Wealth),
        Consumable.Scribe => new(1, Mark: Rune.Mystic),
        Consumable.Enlighten => new(1, Mark: Rune.Wisdom),
        Consumable.Resonate => new(1, Mark: Rune.Echo),
        Consumable.Decline => new(2, Steps: -1),
        Consumable.Descent => new(2, Steps: -2, Price: 4),
        Consumable.Plunge => new(1, Steps: -3, Price: 4),
        Consumable.Mirror => new(2, Change: CardChange.CopyRank, Price: 4),
        Consumable.Refashion => new(3, Change: CardChange.CopySuit, Price: 4),
        Consumable.Exchange => new(2, Change: CardChange.SwapRanks),
        Consumable.Rebirth => new(3, Change: CardChange.Reroll),
        Consumable.Impersonate => new(2, Change: CardChange.CopyCard, Price: 5),
        Consumable.RoyalBlood => new(1, Change: CardChange.Royal, Price: 4),
        Consumable.Supremacy => new(1, Change: CardChange.Ace, Price: 5),
        Consumable.Reinforce => new(1, Change: CardChange.Reinforce, Price: 6),
        Consumable.Enchant => new(2, Change: CardChange.Enchant, Price: 4),
        Consumable.Replicate => new(2, Change: CardChange.Replicate, Price: 4),
        Consumable.Reforge => new(1, Change: CardChange.Reforge),
        Consumable.Inscription => new(2, Change: CardChange.Inscription, Price: 5),
        Consumable.Engrave => new(2, Change: CardChange.Engrave, Price: 5),
        Consumable.Rewrite => new(1, Change: CardChange.Rewrite),
        Consumable.Reflection => new(2, Change: CardChange.Reflection, Price: 6),
        Consumable.Distortion => new(1, Change: CardChange.Distortion, Price: 4),
        Consumable.Awakening => new(1, Change: CardChange.Awakening, Price: 8),
        Consumable.MidasTouch => new(3, Change: CardChange.MidasTouch, Price: 6),
        Consumable.BloodRitual => new(3, Price: 6),
        _ => null
    };

    public static bool IsEconomy(this Consumable item) => item is Consumable.Fortune or
        Consumable.Treasure or Consumable.Prosperity or Consumable.Sacrifice or Consumable.BloodRitual;

    public static bool RequiresChoice(this Consumable item) =>
        item is Consumable.Divination or Consumable.Discovery or Consumable.Genesis;

    public static bool IsCreation(this Consumable item) => item is Consumable.Orbit or Consumable.Conjure
        or Consumable.Stargaze or Consumable.Summon or Consumable.Alchemy or Consumable.Echoes || item.RequiresChoice();

    public static bool IsBattleSpell(this Consumable item) => item is >= Consumable.SecondWind and <= Consumable.LastStand;
    public static bool IsSpell(this Consumable item) => item.IsBattleSpell() || item.IsEssenceSpell() || item.IsCreation() || item.IsEconomy() || item.Spell() != null;

    private static readonly (string Hand, Consumable I, Consumable II, Consumable III)[] Families =
    [
        ("High Card", Consumable.Beacon, Consumable.BeaconII, Consumable.BeaconIII),
        ("Pair", Consumable.Twins, Consumable.TwinsII, Consumable.TwinsIII),
        ("Two Pair", Consumable.Scales, Consumable.ScalesII, Consumable.ScalesIII),
        ("Three of a Kind", Consumable.Trinity, Consumable.TrinityII, Consumable.TrinityIII),
        ("Straight", Consumable.Arrow, Consumable.ArrowII, Consumable.ArrowIII),
        ("Flush", Consumable.River, Consumable.RiverII, Consumable.RiverIII),
        ("Full House", Consumable.Hearth, Consumable.HearthII, Consumable.HearthIII),
        ("Four of a Kind", Consumable.Fortress, Consumable.FortressII, Consumable.FortressIII),
        ("Straight Flush", Consumable.Comet, Consumable.CometII, Consumable.CometIII),
        ("Royal Flush", Consumable.Sovereign, Consumable.SovereignII, Consumable.SovereignIII),
    ];

    private static readonly Dictionary<Consumable, (string Hand, Consumable Base, int Tier)> Stars = BuildStars();

    private static Dictionary<Consumable, (string, Consumable, int)> BuildStars()
    {
        var stars = new Dictionary<Consumable, (string, Consumable, int)>();
        foreach (var family in Families)
        {
            stars.Add(family.I, (family.Hand, family.I, 1));
            stars.Add(family.II, (family.Hand, family.I, 2));
            stars.Add(family.III, (family.Hand, family.I, 3));
        }
        return stars;
    }

    public static IEnumerable<Consumable> Constellations()
    {
        foreach (var family in Families)
        {
            yield return family.I;
            yield return family.II;
            yield return family.III;
        }
    }

    public static string DisplayName(this Consumable item) =>
        item == Consumable.MidasTouch ? "Midas Touch" :
        item == Consumable.BloodRitual ? "Blood Ritual" :
        item == Consumable.SecondWind ? "Second Wind" :
        item == Consumable.FreshStart ? "Fresh Start" :
        item == Consumable.LastStand ? "Last Stand" :
        item == Consumable.RoyalBlood ? "Royal Blood" :
        Stars.TryGetValue(item, out var star) ? $"{star.Base} {new string('I', star.Tier)}" : item.ToString().Replace("II", " II");

    public static string Combination(this Consumable item) => Stars[item].Hand;
    public static int Tier(this Consumable item) => Stars[item].Tier;
    public static Consumable BaseStar(this Consumable item) => Stars[item].Base;

    public static string LevelDescription(this Consumable item, int levels) =>
        $"{item.Combination()} +{levels} {(levels == 1 ? "level" : "levels")}\n" +
        $"+{levels * ScoreChallenge.BonusPerLevel} bonus, +{levels * ScoreChallenge.MultiplierPerLevel} multiplier";

    public static ConsumableInfo Info(this Consumable item) => item switch
    {
        Consumable.Echoes => new(5, "Copy your last Spell\nexcept Echoes."),
        Consumable.Divination => new(5, "Choose 1 of 3\nConstellations."),
        Consumable.Discovery => new(7, "Choose 1 of 3 Artifacts."),
        Consumable.Genesis => new(8, "Create a card of any\nrank and suit."),
        Consumable.BloodRitual => new(6, "Destroy 1–3 cards.\nGain 5 coins each."),
        Consumable.SecondWind => new(5, "+1 play this battle."),
        Consumable.FreshStart => new(4, "+2 discards this battle."),
        Consumable.Expansion => new(5, "+2 hand size this battle."),
        Consumable.Overload => new(3, "+100 points next play."),
        Consumable.Amplify => new(3, "+10 Mult next play."),
        Consumable.Surge => new(5, "×2 Mult next play."),
        Consumable.Rewind => new(3, "Return the last discard to the deck."),
        Consumable.Foresight => new(2, "Reveal the next 5 cards."),
        Consumable.Reshuffle => new(2, "Shuffle the remaining deck."),
        Consumable.LastStand => new(5, "×3 Mult next play. Requires 1 play left."),
        Consumable.Transmute => new(4, "Random Essence on a card or Artifact."),
        Consumable.Illuminate => new(6, "Radiant · +50 points on a card or Artifact."),
        Consumable.Ascension => new(7, "Ethereal · +10 mult on a card or Artifact."),
        Consumable.Refraction => new(8, "Iridescent · ×1.5 mult on a card or Artifact."),
        Consumable.Abyss => new(10, "Abyssal · +1 slot. Artifacts only."),
        Consumable.Fortune => new(3, "Double your coins.\nGain up to 20 coins."),
        Consumable.Treasure => new(3, "Gain 8 coins."),
        Consumable.Prosperity => new(3, "Gain 3 coins per\nowned Artifact."),
        Consumable.Sacrifice => new(3, "Destroy 1 card for coins\nequal to its base points."),
        _ when item.Spell() is CardSpell spell => new(spell.Price, spell.Description),
        Consumable.Orbit => new(4, "Create and store one\nTwins I Constellation."),
        Consumable.Conjure => new(4, "Create up to 2\nrandom Spells."),
        Consumable.Stargaze => new(4, "Create up to 2 random\nConstellations."),
        Consumable.Summon => new(4, "Create 1 random\nArtifact."),
        Consumable.Alchemy => new(4, "Create 1 Spell and\n1 Constellation."),
        _ => new((item.BaseStar() == Consumable.Beacon ? 3 : 4) + 2 * (item.Tier() - 1),
            item.LevelDescription(item.Tier()))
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
        if (ExtraCards != null)
        {
            RunCards.AddRange(ExtraCards);
            ExtraCards = null;
        }
        if (ArtifactEssences != null)
        {
            foreach (var pair in ArtifactEssences) SlotEssences[Artifacts.IndexOf(pair.Key)] = pair.Value;
            ArtifactEssences = null;
        }
        if (DiscardCharges != null)
            for (int i = 0; i < DiscardCharges.Count; i++)
                if (DiscardCharges[i] is { Slot: < 0 } charge)
                    DiscardCharges[i] = charge with { Slot = Artifacts.IndexOf(charge.Owner) };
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

    public int HandLevel(string hand) => StartingLevel + Bonus(Blessing.ArcaneKnowledge) + HandUpgrades.GetValueOrDefault(hand);

    public ScorePreview WithConstellations(ScorePreview score)
    {
        if (score.Multiplier == 0) return score;
        int increases = HandLevel(score.Combination) - 1;
        return score with
        {
            HandBonus = score.HandBonus + BonusPerLevel * increases,
            Multiplier = score.Multiplier + MultiplierPerLevel * increases
        };
    }
    public int CoinGain(Consumable item, Card target = null, bool purchasing = false, int count = 0) => item switch
    {
        Consumable.Fortune => System.Math.Clamp(Coins - (purchasing ? CardPrice(item.Info().Price) : 0), 0, 20),
        Consumable.Treasure => 8,
        Consumable.Prosperity => 3 * Artifacts.Count,
        Consumable.Sacrifice => target?.BasePoints ?? 0,
        Consumable.BloodRitual => 5 * count,
        _ => 0
    };

    public string PurchaseBlock(Consumable item, bool immediate)
    {
        if (CurrentShop == null || CurrentShop.Opening != null ||
            CurrentShop.Find(new ShopOffer(Consumable: item)) < 0) return "Unavailable";
        if (Coins < CardPrice(item.Info().Price)) return "Not enough coins";
        if (immediate && item.IsBattleSpell()) return "Use in battle only";
        if (immediate && item.IsEssenceSpell()) return EssenceUseBlock(item);
        if (immediate && item.Spell() != null) return "Requires a selected card in battle";
        if (immediate && item.IsEconomy() && CoinGain(item, purchasing: true) == 0)
            return "No coins to gain. Store for later.";
        if (immediate && item.IsCreation()) return CreationBlock(item, stored: false);
        if (!immediate && Consumables.Count >= ConsumableSlots)
            return "No free consumable slot";
        return null;
    }

    public bool TryBuy(Consumable item, bool immediate)
    {
        if (immediate && (item.IsEssenceSpell() || item.RequiresChoice())) return false;
        if (PurchaseBlock(item, immediate) != null) return false;
        PayForPurchase(CardPrice(item.Info().Price));
        CountConsumable(item, "Purchased");
        if (immediate) FinishCast(item, null);
        else Consumables.Add(item);
        CurrentShop.MarkSold(CurrentShop.Find(new ShopOffer(Consumable: item)));
        return true;
    }

    public bool CanUse(int slot, IReadOnlyList<Card> selected)
    {
        if (slot < 0 || slot >= Consumables.Count) return false;
        var item = Consumables[slot];
        if (item.IsBattleSpell()) return false; // Requires live battle counters and piles.
        if (item.IsEssenceSpell()) return EssenceUseBlock(item) == null;
        if (item.IsCreation()) return CreationBlock(item, stored: true) == null;
        if (item.Spell() is not CardSpell spell) return !item.IsEconomy() || CoinGain(item) > 0;
        if (CurrentShop != null || !spell.ValidTargets(selected)) return false;
        if (spell.Mark != Rune.None && selected[0].Rune == spell.Mark) return false;
        if (spell.Effect != Enhancement.None && !selected[0].Enhancements.CanReceive(spell.Effect))
            return false;
        var seen = new HashSet<Card>();
        foreach (var card in selected)
            if (!seen.Add(card) || card.Suit == spell.Target) return false;
        return true;
    }

    public bool TryUse(int slot, List<Card> hand, List<Card> selected, Deck drawPile, int? replacement = null,
        int sourceIndex = 0)
    {
        if (!CanUse(slot, selected)) return false;
        var item = Consumables[slot];
        int initialTargetCount = selected.Count;
        int beforeTargetCoins = Coins;
        if (item.IsEssenceSpell() || item.RequiresChoice()) return false;
        if (item == Consumable.Duplicate)
        {
            var source = selected[0];
            if (drawPile == null || !hand.Contains(source)) return false;
            var copy = new PlayingCard(source.Rank, source.Suit, source.Enhancements, source.Rune, source.Essence);
            copy = AcquirePlayingCard(copy);
            drawPile.InsertRandomly(copy.CreateCopy());
        }
        else if (item.Spell() is CardSpell spell)
        {
            if (spell.IsModifier && !spell.ValidChoice(selected, sourceIndex, replacement)) return false;
            if (spell.Mark != Rune.None && replacement != (spell.NeedsReplacement(selected[0]) ? 0 : (int?)null))
                return false;
            if (spell.Effect != Enhancement.None)
            {
                var slots = selected[0].Enhancements;
                if (slots.Full != replacement.HasValue || replacement < 0 || replacement >= slots.Count)
                    return false;
                if (replacement is int index && slots[index] == spell.Effect) return false;
            }
            // Remove all original copies before adding results, even when ranks overlap.
            var next = new List<PlayingCard>(RunCards);
            // Keep the original selection until both sides of a swap have been read.
            var first = selected[0];
            foreach (var card in selected)
                if (!hand.Contains(card) || !next.Remove(card.RunCopy()))
                    return false;

            for (int i = 0; i < selected.Count; i++)
            {
                var card = selected[i];
                if (spell.Destroys) hand.Remove(card);
                else
                {
                    if (spell.UsesSource && i == 0)
                    {
                        next.Add(first.RunCopy());
                        continue;
                    }
                    var other = spell.Change == CardChange.SwapRanks && i == 0 ? selected[1] : first;
                    var result = spell.IsModifier
                        ? spell.Modify(card.RunCopy(), first, sourceIndex, replacement)
                        : spell.Transform(card, replacement, other);
                    next.Add(result);
                    hand[hand.IndexOf(card)] = selected[i] = result.CreateCopy();
                }
            }
            if (item.IsEconomy()) AddCoins(CoinGain(item, selected[0], count: selected.Count));
            if (spell.Destroys)
            {
                Grow(Artifact.Executioner, selected.Count);
                selected.Clear();
            }
            RunCards = next;
        }
        AddStat("Spells", item, "Cards targeted", initialTargetCount);
        AddStat("Spells", item, "Target coins gained", System.Math.Max(0, Coins - beforeTargetCoins));
        FinishCast(item, slot);
        return true;
    }
    public bool TrySellConsumable(int slot)
    {
        if (slot < 0 || slot >= Consumables.Count) return false;
        CountConsumable(Consumables[slot], "Sold");
        AddCoins(SalePrice(Consumables[slot].Info().Resale));
        Consumables.RemoveAt(slot);
        return true;
    }
}
