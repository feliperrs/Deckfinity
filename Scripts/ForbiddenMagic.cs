using System;
using System.Linq;
using System.Text.Json.Serialization;

public enum ForbiddenMagic { Frenzy, Oblivion, Eclipse, Tribute, Rift, Radiance, Phantom, Mirage, AbyssalPact }

public record MagicInfo(string Symbol, string Effect, int Plays = 0, int Discards = 0,
    int HandSize = 0, int Bonus = 0, int Multiplier = 0, Essence Finish = Essence.None, int Targets = 0);

public static class MagicCatalog
{
    public const int Price = 6;
    public const int OfferPercent = 5;

    public static string DisplayName(this ForbiddenMagic item) =>
        item == ForbiddenMagic.AbyssalPact ? "Abyssal Pact" : item.ToString();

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
        _ => throw new ArgumentOutOfRangeException(nameof(item))
    };
}

public partial class ScoreChallenge
{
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
        if (item == ForbiddenMagic.AbyssalPact && !Artifacts.Any(a => EssenceOf(a) == ArtifactEssence.None))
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

    private void ApplyMagic(ForbiddenMagic item)
    {
        var effect = item.Info();
        LastEssenceCast = null;
        if (effect.Targets > 0)
        {
            // Shuffle indices so identical copies are distinct and no copy is picked twice.
            var eligible = Enumerable.Range(0, RunCards.Count)
                .Where(i => RunCards[i].Essence == Essence.None).ToArray();
            Random.Shared.Shuffle(eligible);
            var chosen = eligible.Take(effect.Targets).ToArray();
            foreach (int i in chosen)
                RunCards[i] = RunCards[i] with { Essence = effect.Finish };
            LastEssenceCast = $"{effect.Finish} · " + string.Join(" ", chosen.Select(i => RunCards[i].ShortName()));
        }
        else if (item == ForbiddenMagic.AbyssalPact)
        {
            var eligible = Artifacts.Where(a => EssenceOf(a) == ArtifactEssence.None).ToArray();
            var target = eligible[Random.Shared.Next(eligible.Length)];
            TrySetArtifactEssence(target, ArtifactEssence.Abyssal);
            LastEssenceCast = $"Abyssal · {target.Info().Name}";
        }
        Grow(Artifact.DarkGrimoire);
        Coins += 8 * EffectCount(Artifact.ForbiddenTreasure);
        bool protectedCast = MagicSuccesses(Artifact.DarkProtection) > 0 || RollBlessing(Blessing.DarkProtection, 50);
        int Change(int amount) => protectedCast ? Math.Max(0, amount) : amount;
        MaxPlays = Math.Max(1, MaxPlays + Change(effect.Plays));
        MaxDiscards = Math.Max(1, MaxDiscards + Change(effect.Discards));
        HandSize = Math.Max(1, HandSize + Change(effect.HandSize));
        MagicBonus += effect.Bonus;
        MagicMultiplier += effect.Multiplier;
    }
}
