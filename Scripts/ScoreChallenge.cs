public enum ChallengeState
{
    Playing, Victory, GameOver
}

public static class ScoreChallenge
{
    public const int TargetScore = 300;

    public static ChallengeState Evaluate(int score, int playsRemaining, int handSize, int deckSize)
    {
        // A winning final play takes priority over both loss conditions.
        if (score >= TargetScore)
            return ChallengeState.Victory;

        if (playsRemaining == 0 || (handSize == 0 && deckSize == 0))
            return ChallengeState.GameOver;

        return ChallengeState.Playing;
    }
}
