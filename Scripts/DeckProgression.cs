using System;
using System.Numerics;
using System.Text.Json.Serialization;

public enum DeckKind { Standard }

public sealed record DeckProgress(DeckKind Kind = DeckKind.Standard, int Level = 1, int Experience = 0,
    [property: JsonConverter(typeof(PrestigeJsonConverter))] BigInteger Prestige = default, DeckSkillRanks Skills = default)
{
    [JsonIgnore] public decimal ScoreBonus => 0.005m * (Level - 1);
    [JsonIgnore] public BigInteger SkillPoints => Prestige * 20 + Level / 5;
    [JsonIgnore] public BigInteger AvailableSkillPoints => SkillPoints - Skills.Spent;
    [JsonIgnore] public string Name => "Standard Deck";

    public bool IsValid() => Enum.IsDefined(Kind) && Prestige.Sign >= 0 && Level >= 1 &&
        Level <= DeckProgression.MaxLevel && Experience >= 0 && Skills.IsValid() && AvailableSkillPoints >= 0 &&
        (Level == DeckProgression.MaxLevel ? Experience == 0 : Experience < DeckProgression.RequiredExperience(Level));
}

public static class DeckProgression
{
    public const int MaxLevel = 100;

    public static int RequiredExperience(int level)
    {
        if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
        return level == MaxLevel ? 0 : 100 + 10 * (level - 1);
    }

    public static int VictoryExperience(int world, string category) =>
        2 * EquipmentProgression.VictoryExperience(world, category);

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
