using System;
using System.Collections.Generic;
using System.Linq;

public readonly record struct CardOutcome(int Multiplier, int Coins, bool Breaks);

// Roll once per scoring activation. The preview never creates this object.
public sealed class PlayEffects
{
    private readonly Dictionary<Card, CardOutcome> _outcomes = new();
    private readonly Dictionary<Card, CardOutcome[]> _activations = new();
    public CardOutcome Activation(Card card, int index) => _activations[card][index];
    public CardOutcome this[Card card] => _outcomes.GetValueOrDefault(card);
    public int Multiplier => _outcomes.Values.Sum(effect => effect.Multiplier);
    public int Coins => _outcomes.Values.Sum(effect => effect.Coins);
    public int PactCost { get; }
    public Card FirstScoringCard { get; }
    public bool Scored(Card card) => _outcomes.ContainsKey(card);
    private readonly HashSet<Card> _consumed = new();
    public bool IsConsumed(Card card) => _consumed.Contains(card);

    public PlayEffects(IEnumerable<Card> scoringCards, Func<int, int> roll, ScoreChallenge challenge = null,
        ActivationPlan plan = null)
    {
        PactCost = challenge?.PactCost ?? 0;
        if (challenge != null && plan == null)
        {
            var scoring = scoringCards.ToArray();
            plan = new ActivationPlan(scoring, scoring.Length, challenge, roll);
            scoringCards = scoring;
        }
        foreach (var card in scoringCards)
        {
            FirstScoringCard ??= card;
            var results = new CardOutcome[plan?.Count(card) ?? card.ScoringActivations];
            for (int i = 0; i < results.Length; i++)
                results[i] = RollActivation(card, roll, challenge);
            _activations.Add(card, results);
            // Resolve breakage once after every activation has scored.
            _outcomes.Add(card, new(results.Sum(r => r.Multiplier), results.Sum(r => r.Coins),
                results.Any(r => r.Breaks)));
        }
        int eaters = challenge?.EffectCount(Artifact.SoulEater) ?? 0;
        if (eaters > 0)
        {
            // Echo repeats scoring, but each physical survivor has only one chance to be consumed.
            var survivors = _outcomes.Keys.Where(card => !_outcomes[card].Breaks).ToList();
            while (eaters-- > 0 && survivors.Count > 0)
            {
                int index = roll(survivors.Count);
                _consumed.Add(survivors[index]);
                survivors.RemoveAt(index);
            }
        }
    }

    private static CardOutcome RollActivation(Card card, Func<int, int> roll, ScoreChallenge challenge)
    {
        int multiplier = 0, coins = card.Rune == Rune.Wealth ? RuneCatalog.WealthCoins : 0;
        var slots = card.Enhancements;
        for (int i = 0; i < slots.Copies(Enhancement.Lucky); i++)
        {
            if (roll(100) < 20) multiplier += 20;
            if (roll(100) < 5) coins += 20;
        }
        bool breaks = slots.Copies(Enhancement.Crystal) > 0 && roll(100) < 25;
        return new(multiplier, coins + (challenge?.ProspectorCoins(roll) ?? 0), breaks);
    }
}

public partial class ScoreChallenge
{
    public void ApplyPlayEffects(PlayEffects effects, IReadOnlyList<Card> played, List<Card> history,
        Deck drawPile = null, bool firstPlay = false)
    {
        Coins += effects.Coins - effects.PactCost;
        DiscardCharges.Clear();
        foreach (var card in played)
        {
            if (effects[card].Breaks || effects.IsConsumed(card))
            {
                if (RunCards.Remove(card.RunCopy())) Grow(Artifact.Executioner);
            }
            else if (effects.Scored(card))
                history.Add(TransformScoringCard(card, firstPlay && card == effects.FirstScoringCard,
                    played.Count == 1, drawPile));
            else history.Add(card);
        }
    }
}
