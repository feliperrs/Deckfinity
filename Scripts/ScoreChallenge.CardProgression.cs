using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json.Serialization;

public partial class ScoreChallenge
{
    [JsonInclude] public List<CardProgress> ActiveCards { get; private set; } = new();
    [JsonInclude] public HashSet<CardIdentity> ScoredCardIdentities { get; private set; } = new();
    [JsonInclude] public HashSet<CardIdentity> PlayedCardIdentities { get; private set; } = new();

    public void SetCardProgress(IEnumerable<CardProgress> cards)
    {
        var snapshot = cards?.ToList();
        if (!CardProgression.ValidCollection(snapshot)) throw new ArgumentException("Invalid card progression snapshot.");
        ActiveCards = snapshot;
    }

    public CardProgress ProgressOf(Card card)
    {
        var identity = CardIdentity.Of(card);
        return ActiveCards.Find(progress => progress.Identity == identity) ?? new CardProgress(identity);
    }

    public decimal ScoringPointsOf(Card card) => (decimal)BigInteger.Min(
        card.ScoringPoints + ProgressOf(card).PointBonus, new BigInteger(decimal.MaxValue));

    public void RecordScoringCards(IEnumerable<Card> cards)
    {
        if (Reward != null) return;
        ScoredCardIdentities.UnionWith(cards.Select(CardIdentity.Of));
        PlayedCardIdentities.UnionWith(ScoredCardIdentities);
    }

    public void RecordPlayedCards(IEnumerable<Card> cards)
    {
        if (Reward != null) return;
        PlayedCardIdentities.UnionWith(cards.Select(CardIdentity.Of));
    }

    internal void ClearScoredCards()
    {
        ScoredCardIdentities.Clear();
        PlayedCardIdentities.Clear();
    }

    internal void MigratePlayedCards()
    {
        if (ScoredCardIdentities != null)
            PlayedCardIdentities = new HashSet<CardIdentity>(ScoredCardIdentities);
    }

    internal bool HasValidCardProgress() => CardProgression.ValidCollection(ActiveCards) && ScoredCardIdentities != null &&
        ScoredCardIdentities.Count <= 52 && ScoredCardIdentities.All(identity => identity.IsValid()) &&
        PlayedCardIdentities != null && PlayedCardIdentities.Count <= 52 && PlayedCardIdentities.All(identity => identity.IsValid()) &&
        PlayedCardIdentities.IsSupersetOf(ScoredCardIdentities);
}
