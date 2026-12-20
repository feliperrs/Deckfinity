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
    [JsonIgnore] public int PointBonus => Level / 5;
    public bool IsValid() => Identity.IsValid() && Prestige.Sign >= 0 && Level is >= 1 and <= CardProgression.MaxLevel &&
        Experience >= 0 && (Level == CardProgression.MaxLevel ? Experience == 0 : Experience < CardProgression.RequiredExperience(Level));
}

public static class CardProgression
{
    public const int MaxLevel = 100;
    public static int RequiredExperience(int level)
    {
        if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
        return level == MaxLevel ? 0 : 20 + 2 * (level - 1);
    }

    public static int VictoryExperience(int world, string category) => EquipmentProgression.VictoryExperience(world, category);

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

public sealed record CardExperienceGain(CardProgress Before, CardProgress After, int AppliedExperience)
{
    public bool IsValid(int grant) => Before != null && After != null && Before.IsValid() && After.IsValid() &&
        AppliedExperience >= 0 && CardProgression.AddExperience(Before, grant, out int applied) == After && AppliedExperience == applied;
}

public sealed record CardExperienceReceipt(int ExperiencePerCard, List<CardExperienceGain> Gains)
{
    public bool IsValid() => ExperiencePerCard > 0 && Gains != null && Gains.Count <= 52 &&
        Gains.All(gain => gain != null && gain.IsValid(ExperiencePerCard)) &&
        Gains.Select(gain => gain.Before.Identity).Distinct().Count() == Gains.Count;
}
