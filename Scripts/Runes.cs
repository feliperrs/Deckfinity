using System;
using System.Collections.Generic;
using System.Linq;

public enum Rune { None, Wealth, Mystic }

public static class RuneCatalog
{
    public const int WealthCoins = 3;

    public static string Description(this Rune rune) => rune switch
    {
        Rune.Wealth => $"Wealth · +{WealthCoins} coins on score",
        Rune.Mystic => "Mystic · Spell on discard",
        _ => ""
    };
}

public partial class ScoreChallenge
{
    public int ApplyDiscardRunes(IEnumerable<Card> discarded)
    {
        int count = Math.Min(ConsumableSlots - Consumables.Count, discarded.Count(c => c.Rune == Rune.Mystic));
        if (count <= 0) return 0;
        var spells = Enum.GetValues<Consumable>().Where(item => item.IsSpell()).ToArray();
        for (int i = 0; i < count; i++)
            Consumables.Add(spells[Random.Shared.Next(spells.Length)]);
        return count;
    }
}
