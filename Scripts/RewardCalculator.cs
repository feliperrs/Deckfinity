public record ChallengeReward(int BaseReward, int PlaysBonus, int DiscardBonus, int GoldenBonus = 0)
{
    public Artifact? Legacy { get; init; }
    public Consumable? Gift { get; init; }
    public Consumable? WisdomCard { get; init; }
    public int WisdomGranted { get; init; }
    public int WisdomTotal { get; init; }
    public int ArtifactBonus { get; init; }
    public int BlessingBonus { get; init; }
    public int GreedBonus { get; init; }
    public int Total => ArtifactBonus + BaseReward + PlaysBonus + DiscardBonus + GoldenBonus + BlessingBonus + GreedBonus;
}

public static class RewardCalculator
{
    public static ChallengeReward Calculate(int battleNumber, int playsRemaining, int discardsRemaining, int golden = 0)
    {
        int baseReward = 3 + (battleNumber - 1);
        return new ChallengeReward(baseReward, playsRemaining * 3, discardsRemaining, golden * 3);
    }
}
