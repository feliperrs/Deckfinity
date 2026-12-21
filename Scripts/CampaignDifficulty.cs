using System;

public static class CampaignDifficulty
{
    public const int MaxLevel = 10;
    private static readonly string[] Names = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X" };

    public static bool IsValid(int level) => level is >= 1 and <= MaxLevel;
    public static string Name(int level) => Names[level - 1];
    public static decimal HealthMultiplier(int level)
    {
        decimal multiplier = 1;
        for (int i = 1; i < level; i++) multiplier *= 1.5m;
        return multiplier;
    }

    public static int EnemyHp(int baseHp, int level) =>
        (int)Math.Round(baseHp * HealthMultiplier(level), MidpointRounding.AwayFromZero);

    public static int CoinPercent(int level) => 10 * (level - 1);
    public static decimal ExperienceMultiplier(int level)
    {
        decimal multiplier = 1m;
        for (int i = 1; i < level; i++) multiplier *= 1.2m;
        return multiplier;
    }

    public static int ExperiencePercent(int level) =>
        (int)Math.Round((ExperienceMultiplier(level) - 1m) * 100m, MidpointRounding.AwayFromZero);
    public static int CoinBonus(int coins, int level) =>
        ScoreMath.ClampCoins(((long)coins * CoinPercent(level) + 50) / 100);
    public static int Experience(int experience, int level) =>
        (int)Math.Min(int.MaxValue, Math.Round(experience * ExperienceMultiplier(level), MidpointRounding.AwayFromZero));
    public static int DropChance(int baseChance, int level) => Math.Min(100, baseChance + 2 * (level - 1));
}
