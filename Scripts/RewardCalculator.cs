public record ChallengeReward(int BaseReward, int PlaysBonus, int DiscardBonus, int GoldenBonus = 0)
{
    public Artifact? Legacy { get; init; }
    public Consumable? Gift { get; init; }
    public Consumable? WisdomCard { get; init; }
    public int WisdomGranted { get; init; }
    public int WisdomTotal { get; init; }
    public int ArtifactBonus { get; init; }
    public int BlessingBonus { get; init; }
    public int EquipmentBonus { get; init; }
    public int DeckBonus { get; init; }
    public int ActiveSkillBonus { get; init; }
    public int PassiveSkillBonus { get; init; }
    public int EndlessBonus { get; init; }
    public int EventBonus { get; init; }
    public int DifficultyBonus { get; init; }
    public int GreedBonus { get; init; }
    public int Total => ScoreMath.ClampCoins((long)ArtifactBonus + BaseReward + PlaysBonus + DiscardBonus +
        GoldenBonus + BlessingBonus + EquipmentBonus + GreedBonus + DeckBonus + ActiveSkillBonus + PassiveSkillBonus + DifficultyBonus + EndlessBonus + EventBonus);
}

public static class RewardCalculator
{
    private static readonly int[] BaseRewards =
    {
        5, 6, 8, 12,
        8, 10, 13, 17,
        12, 15, 20, 25
    };
    public const int CoinsPerUnusedPlay = 2;
    public const int CoinsPerUnusedDiscard = 1;
    public const int CoinsPerGoldenCard = 3;

    public static ChallengeReward Calculate(int battleNumber, int playsRemaining, int discardsRemaining,
        int golden = 0, bool preBalance = false)
    {
        int baseReward = preBalance ? 3 + (battleNumber - 1) : BaseRewards[battleNumber - 1];
        int playRate = preBalance ? 3 : CoinsPerUnusedPlay;
        return new ChallengeReward(baseReward, playsRemaining * playRate,
            discardsRemaining * CoinsPerUnusedDiscard, golden * CoinsPerGoldenCard);
    }
}
