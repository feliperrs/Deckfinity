using System;
using System.Text.Json.Serialization;

public enum ForbiddenMagic { Frenzy, Oblivion, Eclipse, Tribute, Rift }

public record MagicInfo(string Symbol, string Effect, int Plays = 0, int Discards = 0,
    int HandSize = 0, int Bonus = 0, int Multiplier = 0);

public static class MagicCatalog
{
    public const int Price = 6;
    public const int OfferPercent = 5;

    public static MagicInfo Info(this ForbiddenMagic item) => item switch
    {
        ForbiddenMagic.Frenzy => new("✷", "+2 plays, −1 discard", Plays: 2, Discards: -1),
        ForbiddenMagic.Oblivion => new("☽", "+3 discards, −1 play", Plays: -1, Discards: 3),
        ForbiddenMagic.Eclipse => new("◉", "+2 multiplier, −1 hand size", HandSize: -1, Multiplier: 2),
        ForbiddenMagic.Tribute => new("♜", "+20 hand bonus, −1 discard", Discards: -1, Bonus: 20),
        ForbiddenMagic.Rift => new("✦", "+1 hand size, −1 play", HandSize: 1, Plays: -1),
        _ => throw new ArgumentOutOfRangeException(nameof(item))
    };
}

public partial class ScoreChallenge
{
    [JsonInclude] public int MagicBonus { get; private set; }
    [JsonInclude] public int MagicMultiplier { get; private set; }
    [JsonIgnore] public bool MagicUnlocked => BlessingPurchased && WorldBlessing == Blessing.DarkPact;

    public ScorePreview BaseHandScore(System.Collections.Generic.IReadOnlyList<Card> cards)
    {
        var score = WithConstellations(ScoreCalculator.Calculate(cards));
        if (cards.Count == 0) return score;
        return score with { HandBonus = score.HandBonus + MagicBonus, Multiplier = score.Multiplier + MagicMultiplier };
    }

    public bool CanBuyMagic(ForbiddenMagic item) =>
        MagicUnlocked && CurrentShop != null && CurrentShop.Opening == null &&
        Coins >= MagicCatalog.Price && CurrentShop.Find(new ShopOffer(Magic: item)) >= 0;

    public bool TryBuyMagic(ForbiddenMagic item)
    {
        if (!CanBuyMagic(item)) return false;
        CurrentShop.MarkSold(CurrentShop.Find(new ShopOffer(Magic: item)));
        Coins -= MagicCatalog.Price;
        ApplyMagic(item);
        return true;
    }

    private void ApplyMagic(ForbiddenMagic item)
    {
        var effect = item.Info();
        MaxPlays = Math.Max(1, MaxPlays + effect.Plays);
        MaxDiscards = Math.Max(1, MaxDiscards + effect.Discards);
        HandSize = Math.Max(1, HandSize + effect.HandSize);
        MagicBonus += effect.Bonus;
        MagicMultiplier += effect.Multiplier;
    }
}
