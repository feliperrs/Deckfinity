public record ChallengeReward(int BaseReward, int PlaysBonus, int DiscardBonus)
{
    public int Total => BaseReward + PlaysBonus + DiscardBonus;
}

public static class RewardCalculator
{
    public static ChallengeReward Calculate(int battleNumber, int playsRemaining, int discardsRemaining)
    {
        int baseReward = 3 + (battleNumber - 1);
        return new ChallengeReward(baseReward, playsRemaining * 3, discardsRemaining);
    }
}
