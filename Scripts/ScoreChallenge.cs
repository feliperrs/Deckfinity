public enum ChallengeState
{
    Playing, ChallengeCleared, Shopping, Victory, GameOver
}

public class ScoreChallenge
{
    private static readonly int[] Targets = { 300, 500, 800 };
    private int _index;

    public int Number => _index + 1;
    public int Count => Targets.Length;
    public int TargetScore => Targets[_index];
    public int Coins { get; private set; }
    public int MaxPlays { get; private set; } = 4;
    public int MaxDiscards { get; private set; } = 4;
    public int HandSize { get; private set; } = 8;
    public Shop CurrentShop { get; private set; }
    public ChallengeReward Reward { get; private set; }

    public void AwardVictory(int playsRemaining, int discardsRemaining)
    {
        if (Reward != null)
            return;

        Reward = RewardCalculator.Calculate(Number, playsRemaining, discardsRemaining);
        Coins += Reward.Total;
        if (Number < Count)
            CurrentShop = new Shop();
    }

    public bool TryPurchase(Upgrade item)
    {
        if (CurrentShop == null || !CurrentShop.TryBuy(item, Coins))
            return false;

        Coins -= Shop.Price(item);
        switch (item)
        {
            case Upgrade.ExtraPlay: MaxPlays++; break;
            case Upgrade.ExtraDiscard: MaxDiscards++; break;
            case Upgrade.BiggerHand: HandSize++; break;
        }
        return true;
    }

    public void Advance()
    {
        if (Number < Count && Reward != null)
        {
            _index++;
            Reward = null;
            CurrentShop = null;
        }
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
