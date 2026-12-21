using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Serialization;

public readonly record struct CardIdentity(Rank Rank, Suit Suit)
{
    public bool IsValid() => Enum.IsDefined(Rank) && Enum.IsDefined(Suit);
    [JsonIgnore] public string Name => new PlayingCard(Rank, Suit).ShortName();
    public static CardIdentity Of(Card card) => new(card.Rank, card.OriginalSuit ?? card.Suit);
    public static IReadOnlyList<CardIdentity> Standard { get; } = PlayingCard.Standard
        .Select(card => new CardIdentity(card.Rank, card.Suit)).ToArray();
}

public sealed record CardProgress(CardIdentity Identity, int Level = 1, int Experience = 0,
    [property: JsonConverter(typeof(PrestigeJsonConverter))] BigInteger Prestige = default)
{
    [JsonIgnore] public int LevelPointBonus => Level / 5;
    [JsonIgnore] public BigInteger PermanentPointBonus => Prestige * 5;
    [JsonIgnore] public BigInteger PointBonus => PermanentPointBonus + LevelPointBonus;
    public bool IsValid() => Identity.IsValid() && Prestige.Sign >= 0 && Level is >= 1 and <= CardProgression.MaxLevel &&
        Experience >= 0 && (Level == CardProgression.MaxLevel ? Experience == 0 : Experience < CardProgression.RequiredExperience(Level));
}

public static class CardProgression
{
    public const int MaxLevel = 100;
    public static CardProgress Prestige(CardProgress card)
    {
        if (card == null || !card.IsValid() || card.Level != MaxLevel)
            throw new ArgumentException("Card must reach maximum level before prestige.");
        return card with { Level = 1, Experience = 0, Prestige = card.Prestige + BigInteger.One };
    }

    public static string PrestigePreview(CardProgress card) =>
        $"{card.Identity.Name} · Prestige {card.Prestige} → {card.Prestige + 1}\n" +
        "Level 100 → 1 · XP resets to 0\n" +
        $"Permanent Card Points: +{card.PermanentPointBonus} → +{card.PermanentPointBonus + 5}\n" +
        $"Total bonus after reset: +{card.PermanentPointBonus + 5} Card Points per activation.";
    public static int RequiredExperience(int level)
    {
        if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
        return level == MaxLevel ? 0 : 20 + 2 * (level - 1);
    }

    public static int VictoryExperience(int world, string category) => EquipmentProgression.BaseVictoryExperience(world, category);
    public static int PlayedExperience(int fullExperience) => fullExperience / 2 + fullExperience % 2;

    public static CardProgress AddExperience(CardProgress card, int experience, out int applied)
    {
        if (card == null || !card.IsValid() || experience < 0) throw new ArgumentException("Invalid card experience.");
        int level = card.Level;
        long remaining = (long)card.Experience + experience;
        while (level < MaxLevel && remaining >= RequiredExperience(level))
        {
            remaining -= RequiredExperience(level);
            level++;
        }
        applied = level == MaxLevel ? (int)(experience - remaining) : experience;
        return card with { Level = level, Experience = level == MaxLevel ? 0 : (int)remaining };
    }

    public static bool ValidCollection(IReadOnlyCollection<CardProgress> cards) => cards != null && cards.Count <= 52 &&
        cards.All(card => card != null && card.IsValid()) && cards.Select(card => card.Identity).Distinct().Count() == cards.Count;
}

public sealed record CardExperienceGain(CardProgress Before, CardProgress After, int AppliedExperience, bool PlayedOnly = false)
{
    public int GrantedExperience(int fullExperience) => PlayedOnly ? CardProgression.PlayedExperience(fullExperience) : fullExperience;

    public bool IsValid(int grant) => Before != null && After != null && Before.IsValid() && After.IsValid() &&
        AppliedExperience >= 0 && CardProgression.AddExperience(Before, GrantedExperience(grant), out int applied) == After && AppliedExperience == applied;
}

public sealed record CardExperienceReceipt(int ExperiencePerCard, List<CardExperienceGain> Gains)
{
    public bool IsValid() => ExperiencePerCard > 0 && Gains != null && Gains.Count <= 52 &&
        Gains.All(gain => gain != null && gain.IsValid(ExperiencePerCard)) &&
        Gains.Select(gain => gain.Before.Identity).Distinct().Count() == Gains.Count;
}
