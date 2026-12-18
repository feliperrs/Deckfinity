using System.Text.Json.Serialization;

public enum ChallengeState
{
    Playing, ChallengeCleared, Shopping, Victory, GameOver
}

public class ScoreChallenge
{
    private static readonly int[] Targets = { 300, 500, 800 };
    [JsonInclude] public int Number { get; private set; } = 1;
    public int Count => Targets.Length;
    public int TargetScore => Targets[Number - 1];
    [JsonInclude] public int Coins { get; private set; }
    [JsonInclude] public int MaxPlays { get; private set; } = 4;
    [JsonInclude] public int MaxDiscards { get; private set; } = 4;
    [JsonInclude] public int HandSize { get; private set; } = 8;
    [JsonInclude] public Shop CurrentShop { get; private set; }
    [JsonInclude] public ChallengeReward Reward { get; private set; }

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
            Number++;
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
