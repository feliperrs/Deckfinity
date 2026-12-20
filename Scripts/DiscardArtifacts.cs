using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

public static class DiscardArtifacts
{
    public static ArtifactInfo DiscardInfo(this Artifact item) => item switch
    {
        Artifact.Recycling => new("Recycling", 5, "Next play: +10 points per discarded card", "+10", "225f53"),
        Artifact.Fuel => new("Fuel", 6, "Next play: +2 Mult per discarded card", "+2", "923450"),
        Artifact.Sacrifice => new("Sacrifice", 7, "Next play: ×1.5 Mult per five-card discard", "×1.5", "85325d"),
        Artifact.Focus => new("Focus", 6, "Next play: +15 Mult per single-card discard", "+15", "455399"),
        Artifact.RoyalTribute => new("Royal Tribute", 7, "Next play: +5 Mult per discarded face card", "+5", "793c68"),
        Artifact.AceOffering => new("Ace Offering", 8, "Next play: ×1.5 Mult per discarded Ace", "×1.5", "51448b"),
        Artifact.SecondChance => new("Second Chance", 8, "25% chance to make a discard free", "25%", "216284"),
        Artifact.Fortune => new("Fortune", 7, "Gain 2 coins for discarding a Pair or better", "+2", "85511d"),
        Artifact.Accumulation => new("Accumulation", 7, "+3 Mult per discard action this battle", "+3", "87374b"),
        Artifact.Rebirth => new("Rebirth", 8, "First discard each battle is free", "1st", "27617c"),
        _ => null
    };
}

internal record DiscardCharge(Artifact Owner, Artifact Effect, int Units, int Slot = -1);

public partial class ScoreChallenge
{
    [JsonInclude] internal int DiscardActions { get; private set; }
    [JsonInclude] internal List<DiscardCharge> DiscardCharges { get; private set; } = new();

    [JsonIgnore] internal bool FreeFirstDiscard => DiscardActions == 0 && Artifacts.Contains(Artifact.Rebirth);

    internal void RestoreDiscardHistory(int discardedCards)
    {
        // Older saves tracked cards, not actions. Do not grant another first discard.
        if (Reward == null && discardedCards > 0 && DiscardActions == 0) DiscardActions = 1;
    }

    internal int ResolveDiscard(IReadOnlyList<Card> cards, Func<int, int> roll)
    {
        if (cards.Count == 0) return 0;
        ApplyDiscardRunes(cards);
        ApplyScavenger(cards.Count, roll);
        bool free = FreeFirstDiscard;
        if (free) CountStat("Artifacts", Artifact.Rebirth, "Activations");
        DiscardActions++;
        var rules = Rules;
        bool pays = Artifacts.Contains(Artifact.Fortune) &&
            HandEvaluator.Evaluate(cards, rules, out _, out _) != "High Card";
        for (int i = 0; i < Artifacts.Count; i++)
        {
            if (ResolveEffect(i) is not Artifact effect) continue;
            if (effect == Artifact.SecondChance)
            {
                bool granted = roll(100) < 25;
                free |= granted;
                if (granted) CountStat("Artifacts", effect, "Activations");
            }
            if (effect == Artifact.Fortune && pays)
            {
                AddCoins(2);
                CountStat("Artifacts", effect, "Activations");
                AddStat("Artifacts", effect, "Coins", 2);
            }
            int units = effect switch
            {
                Artifact.Recycling or Artifact.Fuel => cards.Count,
                Artifact.Sacrifice when cards.Count == 5 => 1,
                Artifact.Focus when cards.Count == 1 => 1,
                Artifact.RoyalTribute => cards.Count(rules.IsFace),
                Artifact.AceOffering => cards.Count(card => card.Rank == Rank.Ace),
                _ => 0
            };
            if (units > 0) { DiscardCharges.Add(new(Artifacts[i], effect, units, i)); AddStat("Artifacts", effect, "Discard charges", units); }
        }
        return free || ActiveSkills.ConsumeFreeDiscard() ? 0 : 1;
    }

    // A copy must have earned the bonus itself and still resolve to that effect.
    private int DiscardUnits(int owner, Artifact effect) => effect == Artifact.Accumulation
        ? DiscardActions
        : DiscardCharges.Where(c => c.Slot == owner && c.Effect == effect).Sum(c => c.Units);

    private ScorePreview ApplyDiscardBonus(int owner, Artifact effect, ScorePreview score)
    {
        int units = DiscardUnits(owner, effect);
        decimal mult = score.Multiplier;
        switch (effect)
        {
            case Artifact.Recycling: return score with { CardPoints = ScoreMath.Add(score.CardPoints, 10 * units) };
            case Artifact.Fuel: mult += 2 * units; break;
            case Artifact.Focus: mult += 15 * units; break;
            case Artifact.RoyalTribute: mult += 5 * units; break;
            case Artifact.Accumulation: mult += 3 * units; break;
            case Artifact.Sacrifice:
            case Artifact.AceOffering:
                for (int n = 0; n < units; n++) mult *= 1.5m;
                break;
        }
        return score with { Multiplier = mult };
    }

    internal string DiscardStatus(int index)
    {
        if (ResolveEffect(index) is not Artifact effect || effect.DiscardInfo() == null) return null;
        if (effect == Artifact.Rebirth) return FreeFirstDiscard ? "Ready" : "Used this battle";
        if (effect == Artifact.Accumulation) return $"Current bonus: +{3 * DiscardActions} Mult";
        var bonus = ApplyDiscardBonus(index, effect, new ScorePreview("", 0, 0, 1));
        if (bonus.CardPoints > 0) return $"Next play: +{bonus.CardPoints} points";
        if (bonus.Multiplier == 1) return null;
        return effect is Artifact.Sacrifice or Artifact.AceOffering
            ? $"Next play: ×{bonus.Multiplier:0.####} Mult"
            : $"Next play: +{bonus.Multiplier - 1} Mult";
    }
}
