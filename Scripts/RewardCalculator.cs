public record ChallengeReward(int BaseReward, int PlaysBonus, int DiscardBonus, int GoldenBonus = 0)
{
    public int Total => BaseReward + PlaysBonus + DiscardBonus + GoldenBonus;
}

public static class RewardCalculator
{
    public static ChallengeReward Calculate(int battleNumber, int playsRemaining, int discardsRemaining, int golden = 0)
    {
        int baseReward = 3 + (battleNumber - 1);
        return new ChallengeReward(baseReward, playsRemaining * 3, discardsRemaining, golden * 3);
    }
}
