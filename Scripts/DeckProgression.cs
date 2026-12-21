using System;
using System.Numerics;
using System.Text.Json.Serialization;

public enum DeckKind { Standard, Crimson, Azure, Emerald, Tactician, Fortune, Royal, Commoner, TwinSuit, Arcane, Shadow, Celestial }

public sealed record DeckProgress(DeckKind Kind = DeckKind.Standard, int Level = 1, int Experience = 0,
    [property: JsonConverter(typeof(PrestigeJsonConverter))] BigInteger Prestige = default, DeckSkillRanks Skills = default)
{
    [JsonIgnore] public BigInteger ScoreBonusHalfPercent => Prestige * 20 + Level - 1;
    [JsonIgnore] public decimal ScoreBonus => DeckProgression.CombatBonus(ScoreBonusHalfPercent);
    [JsonIgnore] public string ScoreBonusDisplay => DeckProgression.FormatBonus(ScoreBonusHalfPercent);
    [JsonIgnore] public string PrestigeBonusDisplay => DeckProgression.FormatBonus(Prestige * 20);
    [JsonIgnore] public string NextPrestigeBonusDisplay => DeckProgression.FormatBonus((Prestige + 1) * 20);
    [JsonIgnore] public BigInteger SkillPoints => Prestige * 20 + Level / 5;
    [JsonIgnore] public BigInteger AvailableSkillPoints => SkillPoints - Skills.Spent;
    [JsonIgnore] public string Name => DeckCatalog.Info(Kind).Name;

    public bool IsValid() => Enum.IsDefined(Kind) && Prestige.Sign >= 0 && Level >= 1 &&
        Level <= DeckProgression.MaxLevel && Experience >= 0 && Skills.IsValid() && AvailableSkillPoints >= 0 &&
        (Level == DeckProgression.MaxLevel ? Experience == 0 : Experience < DeckProgression.RequiredExperience(Level));
}

public static class DeckProgression
{
    public const int MaxLevel = 100;

    // Each integer unit is half a percentage point. Keep display and persistence exact at any prestige.
    public static string FormatBonus(BigInteger halfPercent)
    {
        var percent = BigInteger.DivRem(halfPercent, 2, out var half);
        return $"+{percent}.{(half.IsZero ? 0 : 5)}%";
    }

    public static decimal CombatBonus(BigInteger halfPercent)
    {
        var whole = BigInteger.DivRem(halfPercent, 200, out var remainder);
        if (whole >= new BigInteger(decimal.MaxValue)) return decimal.MaxValue;
        return ScoreMath.Add((decimal)whole, (decimal)remainder / 200m);
    }

    public static string PrestigePreview(DeckProgress deck) =>
        $"Prestige {deck.Prestige} → {deck.Prestige + 1}\nLevel 100 → 1 · XP resets to 0\n" +
        $"Permanent bonus {deck.PrestigeBonusDisplay} → {deck.NextPrestigeBonusDisplay}\n" +
        $"Total score bonus after reset: {deck.NextPrestigeBonusDisplay}\nAll skills and earned points are retained.";

    public static DeckProgress Prestige(DeckProgress deck)
    {
        if (deck == null || !deck.IsValid() || deck.Level != MaxLevel)
            throw new ArgumentException("Deck must reach maximum level before prestige.");
        return deck with { Level = 1, Experience = 0, Prestige = deck.Prestige + BigInteger.One };
    }

    public static int RequiredExperience(int level)
    {
        if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
        return level == MaxLevel ? 0 : 100 + 10 * (level - 1);
    }

    public static int VictoryExperience(int world, string category) =>
        4 * EquipmentProgression.BaseVictoryExperience(world, category);

    public static DeckProgress AddExperience(DeckProgress deck, int experience, out int applied)
    {
        if (deck == null || !deck.IsValid() || experience < 0)
            throw new ArgumentException("Invalid deck experience.");
        int level = deck.Level;
        long remaining = (long)deck.Experience + experience;
        while (level < MaxLevel && remaining >= RequiredExperience(level))
        {
            remaining -= RequiredExperience(level);
            level++;
        }
        applied = level == MaxLevel ? (int)(experience - remaining) : experience;
        return deck with { Level = level, Experience = level == MaxLevel ? 0 : (int)remaining };
    }
}

public sealed record DeckExperienceReceipt(DeckProgress Before, DeckProgress After, int GrantedExperience, int AppliedExperience)
{
    public bool IsValid() => Before != null && After != null && Before.IsValid() && After.IsValid() &&
        GrantedExperience > 0 && AppliedExperience >= 0 &&
        DeckProgression.AddExperience(Before, GrantedExperience, out int applied) == After && applied == AppliedExperience;
}
