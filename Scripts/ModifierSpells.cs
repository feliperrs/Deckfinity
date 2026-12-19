using System;
using System.Collections.Generic;
using System.Linq;

public readonly partial record struct CardSpell
{
    public bool IsModifier => Change is >= CardChange.Reinforce and <= CardChange.Awakening;

    private bool ValidModifiers(IReadOnlyList<Card> cards)
    {
        var first = cards[0];
        switch (Change)
        {
            case CardChange.Reinforce: return first.Enhancements.Capacity < 3;
            case CardChange.Enchant: return cards.All(c => !c.Enhancements.Full);
            case CardChange.Replicate:
                for (int i = 0; i < first.Enhancements.Count; i++)
                    if (cards[1].Enhancements.CanReceive(first.Enhancements[i])) return true;
                return false;
            case CardChange.Reforge: return first.Enhancements.Count > 0;
            case CardChange.Inscription: return cards.All(c => c.Rune == Rune.None);
            case CardChange.Engrave: return first.Rune != Rune.None && first.Rune != cards[1].Rune;
            case CardChange.Rewrite: return first.Rune != Rune.None;
            case CardChange.Reflection: return first.Essence != Essence.None && first.Essence != cards[1].Essence;
            case CardChange.Distortion: return first.Essence != Essence.None;
            case CardChange.Awakening:
                return first.Enhancements == default && first.Rune == Rune.None && first.Essence == Essence.None;
            default: return false;
        }
    }

    public bool ValidChoice(IReadOnlyList<Card> cards, int sourceIndex, int? replacement)
    {
        var source = cards[0].Enhancements;
        if (Change == CardChange.Reforge)
            return sourceIndex == 0 && (replacement ?? 0) >= 0 && (replacement ?? 0) < source.Count
                && (source.Count == 1 || replacement.HasValue);
        if (Change != CardChange.Replicate) return sourceIndex == 0 && replacement == null;
        if (sourceIndex < 0 || sourceIndex >= source.Count) return false;
        var target = cards[1].Enhancements;
        return target.CanReceive(source[sourceIndex]) && target.Full == replacement.HasValue &&
            (replacement is not int slot || (slot >= 0 && slot < target.Count && target[slot] != source[sourceIndex]));
    }

    private static T Roll<T>(T current) where T : struct, Enum
    {
        var pool = Enum.GetValues<T>().Where(value => !value.Equals(default(T)) && !value.Equals(current)).ToArray();
        return pool[Random.Shared.Next(pool.Length)];
    }

    internal PlayingCard Modify(PlayingCard card, Card source, int sourceIndex, int? replacement)
    {
        var slots = card.Enhancements;
        switch (Change)
        {
            case CardChange.Reinforce:
                return card with { Enhancements = slots with { ExtraSlots = slots.ExtraSlots + 1 } };
            case CardChange.Enchant:
                var pool = Enum.GetValues<Enhancement>().Where(e => e != Enhancement.None && slots.CanReceive(e)).ToArray();
                return card with { Enhancements = slots.Apply(pool[Random.Shared.Next(pool.Length)], null) };
            case CardChange.Replicate:
                return card with { Enhancements = slots.Apply(source.Enhancements[sourceIndex], replacement) };
            case CardChange.Reforge:
                // Replace the chosen slot even when another slot is empty.
                int index = replacement ?? 0;
                var choices = Enum.GetValues<Enhancement>()
                    .Where(e => e != Enhancement.None && e != slots[index] && slots.CanReceive(e)).ToArray();
                var rolled = choices[Random.Shared.Next(choices.Length)];
                return card with { Enhancements = index switch
                {
                    0 => slots with { First = rolled },
                    1 => slots with { Second = rolled },
                    _ => slots with { Third = rolled }
                }};
            case CardChange.Inscription:
            case CardChange.Rewrite: return card with { Rune = Roll(card.Rune) };
            case CardChange.Engrave: return card with { Rune = source.Rune };
            case CardChange.Reflection: return card with { Essence = source.Essence };
            case CardChange.Distortion: return card with { Essence = Roll(card.Essence) };
            case CardChange.Awakening:
                return card with { Enhancements = slots.Apply(Roll(Enhancement.None), null),
                    Rune = Roll(Rune.None), Essence = Roll(Essence.None) };
            default: throw new InvalidOperationException();
        }
    }
}
