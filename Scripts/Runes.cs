using System;
using System.Collections.Generic;
using System.Linq;

public enum Rune { None, Wealth, Mystic, Wisdom, Echo }

public static class RuneCatalog
{
    public const int WealthCoins = 3;

    public static string Description(this Rune rune) => rune switch
    {
        Rune.Wealth => $"Wealth · +{WealthCoins} coins on score",
        Rune.Mystic => "Mystic · Spell on discard",
        Rune.Wisdom => "Wisdom · Hold at victory",
        Rune.Echo => "Echo · Score twice",
        _ => ""
    };
}

public partial class ScoreChallenge
{
    private ChallengeReward ApplyWisdom(ChallengeReward reward, IReadOnlyList<Card> held, string winningHand)
    {
        int count = held?.Count(card => card.Rune == Rune.Wisdom) ?? 0;
        if (count == 0 || winningHand == null) return reward;
        var constellation = Enum.GetValues<Consumable>().Single(item =>
            !item.IsSpell() && item.Tier() == 1 && item.Combination() == winningHand);
        int granted = Math.Min(count, ConsumableSlots - Consumables.Count);
        for (int i = 0; i < granted; i++) Consumables.Add(constellation);
        return reward with { WisdomCard = constellation, WisdomGranted = granted, WisdomTotal = count };
    }

    public int ApplyDiscardRunes(IEnumerable<Card> discarded)
    {
        int count = Math.Min(ConsumableSlots - Consumables.Count, discarded.Count(c => c.Rune == Rune.Mystic));
        if (count <= 0) return 0;
        var spells = Enum.GetValues<Consumable>().Where(item => item.IsSpell() && item.IncludeInRoll()).ToArray();
        AddStat("Runes", Rune.Mystic, "Rewards granted", count);
        for (int i = 0; i < count; i++)
            Consumables.Add(CardRarityCatalog.Pick(spells, CardRarityCatalog.Info));
        return count;
    }
}
