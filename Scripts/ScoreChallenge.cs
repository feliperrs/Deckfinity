public enum ChallengeState
{
    Playing, ChallengeCleared, Victory, GameOver
}

public class ScoreChallenge
{
    private static readonly int[] Targets = { 300, 500, 800 };
    private int _index;

    public int Number => _index + 1;
    public int Count => Targets.Length;
    public int TargetScore => Targets[_index];

    public void Advance()
    {
        if (Number < Count)
            _index++;
    }

    public ChallengeState Evaluate(int score, int playsRemaining, int handSize, int deckSize)
    {
        // A winning final play takes priority over both loss conditions.
        if (score >= TargetScore)
            return Number == Count ? ChallengeState.Victory : ChallengeState.ChallengeCleared;

        if (playsRemaining == 0 || (handSize == 0 && deckSize == 0))
            return ChallengeState.GameOver;

        return ChallengeState.Playing;
    }
}
