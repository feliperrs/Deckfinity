using System;
using System.Numerics;
using System.Text.Json.Serialization;

public sealed record PlayerProgress(int Level = 1, int Experience = 0,
    [property: JsonConverter(typeof(PrestigeJsonConverter))] BigInteger Prestige = default)
{
    [JsonIgnore] public BigInteger ScoreBonusQuarterPercent => Prestige * 20 + Level - 1;
    [JsonIgnore] public decimal ScoreBonus => PlayerProgression.CombatBonus(ScoreBonusQuarterPercent);
    [JsonIgnore] public string ScoreBonusDisplay => PlayerProgression.FormatBonus(ScoreBonusQuarterPercent);
    [JsonIgnore] public string PrestigeBonusDisplay => PlayerProgression.FormatBonus(Prestige * 20);
    [JsonIgnore] public string NextPrestigeBonusDisplay => PlayerProgression.FormatBonus((Prestige + 1) * 20);
    [JsonIgnore] public BigInteger SkillPointsPerTree => Prestige * 10 + Level / 10;

    public bool IsValid() => Prestige.Sign >= 0 && Level is >= 1 and <= PlayerProgression.MaxLevel && Experience >= 0 &&
        (Level == PlayerProgression.MaxLevel ? Experience == 0 : Experience < PlayerProgression.RequiredExperience(Level));
}

public static class PlayerProgression
{
    public const int MaxLevel = 100;

    public static int RequiredExperience(int level)
    {
        if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
        return level == MaxLevel ? 0 : 100 + 10 * (level - 1);
    }

    public static int VictoryExperience(int world, string category) => 4 * EquipmentProgression.BaseVictoryExperience(world, category);

    public static string FormatBonus(BigInteger quarterPercent)
    {
        var whole = BigInteger.DivRem(quarterPercent, 4, out var remainder);
        return $"+{whole}.{(int)remainder * 25:00}%";
    }

    public static decimal CombatBonus(BigInteger quarterPercent)
    {
        var whole = BigInteger.DivRem(quarterPercent, 400, out var remainder);
        if (whole >= new BigInteger(decimal.MaxValue)) return decimal.MaxValue;
        return ScoreMath.Add((decimal)whole, (decimal)remainder / 400m);
    }

    public static PlayerProgress AddExperience(PlayerProgress player, int experience, out int applied)
    {
        if (player == null || !player.IsValid() || experience < 0) throw new ArgumentException("Invalid player experience.");
        int level = player.Level;
        long remaining = (long)player.Experience + experience;
        while (level < MaxLevel && remaining >= RequiredExperience(level))
        {
            remaining -= RequiredExperience(level);
            level++;
        }
        applied = level == MaxLevel ? (int)(experience - remaining) : experience;
        return player with { Level = level, Experience = level == MaxLevel ? 0 : (int)remaining };
    }

    public static PlayerProgress Prestige(PlayerProgress player)
    {
        if (player == null || !player.IsValid() || player.Level != MaxLevel)
            throw new ArgumentException("Player must reach maximum level before prestige.");
        return player with { Level = 1, Experience = 0, Prestige = player.Prestige + BigInteger.One };
    }

    public static string PrestigePreview(PlayerProgress player) =>
        $"Prestige {player.Prestige} → {player.Prestige + 1}\nLevel 100 → 1 · XP resets to 0\n" +
        $"Permanent score bonus: {player.PrestigeBonusDisplay} → {player.NextPrestigeBonusDisplay}\n" +
        $"Total score bonus after reset: {player.NextPrestigeBonusDisplay}\n" +
        "All earned skill points, learned skills, equipment, and other progression are retained.";
}

public sealed record PlayerExperienceReceipt(PlayerProgress Before, PlayerProgress After, int GrantedExperience, int AppliedExperience)
{
    [JsonIgnore] public int PointsGained => (int)(After.SkillPointsPerTree - Before.SkillPointsPerTree);
    public bool IsValid() => Before != null && After != null && Before.IsValid() && After.IsValid() &&
        GrantedExperience > 0 && AppliedExperience >= 0 &&
        PlayerProgression.AddExperience(Before, GrantedExperience, out int applied) == After && AppliedExperience == applied;
}
