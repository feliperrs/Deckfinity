using System.Text.Json.Serialization;
using System.Collections.Generic;

public enum ChallengeState
{
    Playing, ChallengeCleared, Shopping, Victory, GameOver
}

public partial class ScoreChallenge
{
    private static readonly Enemy[] Battles =
    {
        new("Slime", "Normal", 300, Passive.DamageResistance),
        new("Goblin", "Normal", 500, Passive.FewerDiscards),
        new("Skeleton King", "Boss", 800, Passive.LowerMultiplier)
    };
    [JsonInclude] public int Number { get; private set; } = 1;
    public int Count => Battles.Length;
    [JsonIgnore] public Enemy Opponent => Battles[Number - 1];
    [JsonIgnore] public Enemy NextOpponent => Number < Count ? Battles[Number] : null;
    [JsonInclude] public int Coins { get; private set; }
    [JsonInclude] public int MaxPlays { get; private set; } = 4;
    [JsonInclude] public int MaxDiscards { get; private set; } = 4;
    [JsonInclude] public int HandSize { get; private set; } = 8;
    [JsonInclude] public Shop CurrentShop { get; private set; }
    [JsonInclude] public ChallengeReward Reward { get; private set; }
    [JsonInclude] internal List<Artifact> Artifacts { get; private set; } = new();

    [JsonInclude] public int RerollPrice { get; private set; } = 5;

    public bool TryReroll()
    {
        if (CurrentShop == null || CurrentShop.Opening != null || Coins < RerollPrice) return false;
        CurrentShop.Roll(Artifacts, OfferSlots);
        Coins -= RerollPrice;
        RerollPrice++;
        return true;
    }

    public bool CanBuy(Artifact item) => CurrentShop != null && CurrentShop.Opening == null
        && CurrentShop.Find(new ShopOffer(Artifact: item)) >= 0
        && Artifacts.Count < ArtifactSlots && !Artifacts.Contains(item) && Coins >= item.Info().Price;

    public bool TryBuy(Artifact item)
    {
        if (!CanBuy(item)) return false;
        Coins -= item.Info().Price;
        CurrentShop.MarkSold(CurrentShop.Find(new ShopOffer(Artifact: item)));
        Artifacts.Add(item);
        return true;
    }

    public bool TrySell(Artifact item)
    {
        if (!Artifacts.Remove(item)) return false;
        Coins += item.Info().Resale;
        return true;
    }

    public void MoveArtifact(int from, int to)
    {
        if (from < 0 || from >= Artifacts.Count || to < 0 || to >= ArtifactSlots) return;
        var item = Artifacts[from];
        Artifacts.RemoveAt(from);
        Artifacts.Insert(System.Math.Min(to, Artifacts.Count), item);
    }

    public ScorePreview ScoreHand(IReadOnlyList<Card> cards)
    {
        var score = WithConstellations(ScoreCalculator.Calculate(cards));
        if (cards.Count == 0) return score;
        foreach (var item in Artifacts)
            score = item.Apply(score);
        return score;
    }

    public void AwardVictory(int playsRemaining, int discardsRemaining)
    {
        if (Reward != null)
            return;

        Reward = RewardCalculator.Calculate(Number, playsRemaining, discardsRemaining);
        Coins += Reward.Total;
        if (Number < Count)
        {
            CurrentShop = new Shop();
            CurrentShop.Roll(Artifacts, OfferSlots);
            if (PackSlots > Shop.PackCount) CurrentShop.AddPack();
        }
    }

    public void Advance()
    {
        if (Number < Count && Reward != null && CurrentShop?.Opening == null)
        {
            Number++;
            Reward = null;
            CurrentShop = null;
        }
    }

    public ChallengeState Evaluate(int damage, int playsRemaining, int handSize, int deckSize)
    {
        // A winning final play takes priority over both loss conditions.
        if (damage >= Opponent.MaxHp)
            return Number == Count ? ChallengeState.Victory : ChallengeState.ChallengeCleared;

        if (playsRemaining == 0 || (handSize == 0 && deckSize == 0))
            return ChallengeState.GameOver;

        return ChallengeState.Playing;
    }
}
