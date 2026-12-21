using System;
using System.Numerics;

public static class EndlessCampaign
{
    public static int RewardWorld(int world) => Math.Min(world, Campaign.WorldCount);
    public static int RewardBattle(int battle) =>
        (RewardWorld(Campaign.WorldNumber(battle)) - 1) * Campaign.BattlesPerWorld + Campaign.BattleInWorld(battle);

    // Exact rational scaling. Round the result once, including the selected difficulty.
    public static BigInteger Health(int baseHp, int world, int difficulty)
    {
        int depth = Math.Max(0, world - Campaign.WorldCount);
        BigInteger numerator = baseHp * BigInteger.Pow(5, depth) * BigInteger.Pow(3, difficulty - 1);
        BigInteger denominator = BigInteger.Pow(4, depth) * BigInteger.Pow(2, difficulty - 1);
        return (numerator + denominator / 2) / denominator;
    }

    public static int CoinBonus(int coins, int world) => CompoundReward(coins, world, 21, 20, bonusOnly: true);

    public static int Experience(int experience, int world) => CompoundReward(experience, world, 11, 10, bonusOnly: false);

    private static int CompoundReward(int amount, int world, int factor, int divisor, bool bonusOnly)
    {
        if (amount <= 0) return 0;
        int depth = Math.Max(0, world - Campaign.WorldCount);
        // Even one coin at 1.05^500 exceeds Int32.MaxValue; bound the computation after saturation.
        if (depth >= 500) return int.MaxValue;
        BigInteger denominator = BigInteger.Pow(divisor, depth);
        BigInteger numerator = BigInteger.Pow(factor, depth);
        if (bonusOnly) numerator -= denominator;
        return (int)BigInteger.Min(int.MaxValue, ((BigInteger)amount * numerator + denominator / 2) / denominator);
    }

    // Convert the existing decimal score components to exact fractions before applying uncapped
    // deck/player prestige factors. Only the final integral damage is truncated.
    public static BigInteger Damage(decimal cardPoints, decimal handBonus, decimal multiplier,
        EndlessScoreFactors factors, decimal equipmentFactor = 1m, decimal resistance = 1m)
    {
        var (cardNumerator, cardDenominator) = Fraction(cardPoints);
        var (handNumerator, handDenominator) = Fraction(handBonus);
        BigInteger numerator = (cardNumerator * handDenominator + handNumerator * cardDenominator) *
            factors.DeckUnits * factors.PlayerUnits;
        BigInteger denominator = cardDenominator * handDenominator * 200 * 400;
        foreach (decimal factor in new[] { multiplier, factors.OtherDeckFactor, equipmentFactor, resistance })
        {
            var (part, divisor) = Fraction(factor);
            numerator *= part;
            denominator *= divisor;
        }
        return BigInteger.Max(0, numerator / denominator);
    }

    private static (BigInteger Numerator, BigInteger Denominator) Fraction(decimal value)
    {
        int[] bits = decimal.GetBits(value);
        BigInteger numerator = (uint)bits[0] + ((BigInteger)(uint)bits[1] << 32) + ((BigInteger)(uint)bits[2] << 64);
        if (bits[3] < 0) numerator = -numerator;
        return (numerator, BigInteger.Pow(10, (bits[3] >> 16) & 0xff));
    }

    public static string DisplayNumber(BigInteger health)
    {
        string value = health.ToString();
        return value.Length <= 8 ? value : $"{value[0]}.{value.Substring(1, 2)}e{value.Length - 1}";
    }
}

public sealed record EndlessScoreFactors(BigInteger DeckUnits, BigInteger PlayerUnits, decimal OtherDeckFactor);

public sealed record EndlessRecord(DeckKind Deck, int Difficulty, int BattlesWon, Guid Seed, int GeneratorVersion = ProceduralCampaign.LegacyVersion)
{
    public int SeedVersion => GeneratorVersion == 0 ? ProceduralCampaign.LegacyVersion : GeneratorVersion;
    public int WorldReached => BattlesWon / Campaign.BattlesPerWorld + 1;
    public int BossesDefeated => BattlesWon / Campaign.BattlesPerWorld;
    public bool IsValid() => Enum.IsDefined(Deck) && CampaignDifficulty.IsValid(Difficulty) &&
        BattlesWon > 0 && Seed != Guid.Empty && ProceduralCampaign.IsSupportedVersion(SeedVersion);
}
