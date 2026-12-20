using System;
using System.Collections.Generic;
using System.Linq;

public readonly record struct CardOutcome(int Multiplier, int Coins, bool Breaks, int LuckyCoins = 0, int LuckyMultiplier = 0, int GoldenTouchCoins = 0);

// Roll once per scoring activation. The preview never creates this object.
public sealed class PlayEffects
{
    private readonly Dictionary<Card, CardOutcome> _outcomes = new();
    private readonly Dictionary<Card, CardOutcome[]> _activations = new();
    public CardOutcome Activation(Card card, int index) => _activations[card][index];
    public CardOutcome this[Card card] => _outcomes.GetValueOrDefault(card);
    public int Multiplier => _outcomes.Values.Sum(effect => effect.Multiplier);
    public int LuckyCoinBonus { get; }
    public int Coins => LuckyCoinBonus + _outcomes.Values.Sum(effect => effect.Coins);
    public int PactCost { get; }
    private readonly Dictionary<int, decimal> _orbRolls = new();
    public IReadOnlyDictionary<int, decimal> OrbRolls => _orbRolls;

    public const string OrbOdds = "×0.5 · 10%    ×1 · 25%    ×2 · 30%\n×3 · 20%    ×5 · 10%    ×10 · 5%";

    private static decimal OrbFactor(int roll) => roll switch
    {
        < 10 => 0.5m,
        < 35 => 1m,
        < 65 => 2m,
        < 85 => 3m,
        < 95 => 5m,
        _ => 10m
    };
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
            // Golden Touch rolls once per physical scoring card, even with Echo.
            if (challenge?.GoldenTouchCoin(card, roll) == 1)
                results[0] = results[0] with { Coins = results[0].Coins + 1, GoldenTouchCoins = 1 };
            _activations.Add(card, results);
            // Resolve breakage once after every activation has scored.
            _outcomes.Add(card, new(results.Sum(r => r.Multiplier), results.Sum(r => r.Coins),
                results.Any(r => r.Breaks), results.Sum(r => r.LuckyCoins), results.Sum(r => r.LuckyMultiplier), results.Sum(r => r.GoldenTouchCoins)));
        }
        // Roll once per resolved slot, outside the card and retrigger loops.
        if (challenge != null && _outcomes.Count > 0)
            for (int i = 0; i < challenge.Artifacts.Count; i++)
                if (challenge.ResolveEffect(i) == Artifact.ChaosOrb)
                    _orbRolls[i] = OrbFactor(roll(100));

        if (_outcomes.Count > 0) LuckyCoinBonus = challenge?.RollLuckyCoin(roll) ?? 0;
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
        int multiplier = 0, luckyCoins = 0, coins = card.Rune == Rune.Wealth ? RuneCatalog.WealthCoins : 0;
        var slots = card.Enhancements;
        for (int i = 0; i < slots.Copies(Enhancement.Lucky); i++)
        {
            if (roll(100) < 20) multiplier += 20;
            if (roll(100) < 5) luckyCoins += 20;
        }
        bool breaks = slots.Copies(Enhancement.Crystal) > 0 && roll(100) < 25;
        return new(multiplier, coins + luckyCoins + (challenge?.ProspectorCoins(roll) ?? 0), breaks, luckyCoins, multiplier);
    }
}

public partial class ScoreChallenge
{
    public void ApplyPlayEffects(PlayEffects effects, IReadOnlyList<Card> played, List<Card> history,
        Deck drawPile = null, bool firstPlay = false)
    {
        AddCoins((long)effects.Coins - effects.PactCost);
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
