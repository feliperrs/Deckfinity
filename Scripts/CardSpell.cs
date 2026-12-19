using System;
using System.Collections.Generic;

public enum CardChange
{
    Standard, CopyRank, CopySuit, SwapRanks, Reroll, CopyCard, Royal, Ace, MidasTouch,
    Reinforce, Enchant, Replicate, Reforge, Inscription, Engrave, Rewrite, Reflection, Distortion, Awakening
}

public readonly partial record struct CardSpell(int Limit, Suit? Target = null, int Steps = 0, bool Duplicates = false,
    Enhancement Effect = Enhancement.None, Rune Mark = Rune.None, CardChange Change = CardChange.Standard, int Price = 3)
{
    public bool Destroys => Change == CardChange.Standard && Mark == Rune.None && Effect == Enhancement.None && !Duplicates && Target == null && Steps == 0;

    public bool UsesSource => Change is CardChange.CopyRank or CardChange.CopySuit or CardChange.CopyCard
        or CardChange.Replicate or CardChange.Engrave or CardChange.Reflection;

    public bool ValidTargets(IReadOnlyList<Card> cards)
    {
        if (cards.Count < (UsesSource || Change == CardChange.SwapRanks ? 2 : 1) || cards.Count > Limit)
            return false;
        var first = cards[0];
        if (Change == CardChange.MidasTouch)
            foreach (var card in cards)
                if (card.Enhancements.Full) return false;
        if (IsModifier) return ValidModifiers(cards);
        for (int i = 1; i < cards.Count; i++)
        {
            if (Change is CardChange.CopyRank or CardChange.SwapRanks && cards[i].Rank == first.Rank) return false;
            if (Change == CardChange.CopySuit && cards[i].Suit == first.Suit) return false;
            if (Change == CardChange.CopyCard && cards[i].RunCopy() == first.RunCopy()) return false;
        }
        return Change != CardChange.Ace || first.Rank != Rank.Ace;
    }

    public bool NeedsReplacement(Card card) => Mark != Rune.None ? card.Rune != Rune.None
        : Effect != Enhancement.None && card.Enhancements.Full;

    public string Description
    {
        get
        {
            switch (Change)
            {
                case CardChange.MidasTouch: return "Give Golden to 1–3\ncards with space.";
                case CardChange.Reinforce: return "+1 Enhancement slot\non 1 card (max 3).";
                case CardChange.Enchant: return "Random Enhancement on\n1–2 cards with space.";
                case CardChange.Replicate: return "Copy an Enhancement\nfrom card 1 to card 2.";
                case CardChange.Reforge: return "Reroll 1 Enhancement.";
                case CardChange.Inscription: return "Random Rune on 1–2\ncards without Runes.";
                case CardChange.Engrave: return "Copy the first card's Rune\nto the second.";
                case CardChange.Rewrite: return "Reroll 1 Rune.";
                case CardChange.Reflection: return "Copy the first card's\nEssence to the second.";
                case CardChange.Distortion: return "Reroll 1 card's Essence.";
                case CardChange.Awakening: return "Give 1 unmodified card a\nrandom Enhancement,\nRune and Essence.";
                case CardChange.CopyRank: return "Copy the first card's rank\nto the second.";
                case CardChange.CopySuit: return "Copy the first card's suit\nto 1–2 others.";
                case CardChange.SwapRanks: return "Swap the ranks of 2 cards.";
                case CardChange.Reroll: return "Roll a new rank for\n1–3 cards.";
                case CardChange.CopyCard: return "Replace the second card\nwith an exact copy of the first.";
                case CardChange.Royal: return "Turn 1 card into a random\nJ, Q or K.";
                case CardChange.Ace: return "Turn 1 card into an Ace.";
            }
            if (Mark == Rune.Wealth) return "Wealth Rune · 1 card\n+3 coins when scored.";
            if (Mark == Rune.Mystic) return "Mystic Rune · Discard to\ncreate a random Spell.";
            if (Mark == Rune.Wisdom) return "Wisdom · Hold to gain the\nwinning Constellation.";
            if (Mark == Rune.Echo) return "Echo · Trigger this card\ntwice when it scores.";
            if (Effect == Enhancement.Wild) return "Wild · 1 card\nCounts as any suit.";
            if (Effect == Enhancement.Crystal) return "Crystal · ×2 mult\n25% break after scoring";
            if (Effect == Enhancement.Lucky) return "Lucky · 20%: +20 mult\n5%: +20 coins";
            if (Effect == Enhancement.Golden) return "Golden · 1 card\nHold at victory: +3 coins";
            if (Effect == Enhancement.Steel) return "Steel · 1 card\nHold for ×1.5 multiplier";
            if (Effect != Enhancement.None) return $"Enhance 1 card for this run\n{EnhancementSlots.Describe(Effect)}";
            if (Duplicates) return "Copy 1 card into the draw\npile for this run.";
            string cards = Limit == 1 ? "1 card" : $"1–{Limit} cards";
            if (Destroys) return $"Destroy {cards}\nfor this run.";
            if (Target != null) return $"Turn {cards} into\n{Target} for this run.";
            if (Steps < 0) return $"{cards} · Rank {Steps}\nfor this run (2 → A).";
            return $"{cards} · Rank +{Steps}\nfor this run (A → 2).";
        }
    }

    public PlayingCard Transform(Card card, int? replacement = null, Card other = null)
    {
        if (Destroys || Duplicates) throw new System.InvalidOperationException();
        if (Change == CardChange.MidasTouch)
            return card.RunCopy() with { Enhancements = card.Enhancements.Apply(Enhancement.Golden, null) };
        int offset = card.Rank - Rank.Two;
        var rank = Rank.Two + ((offset + Steps + 13) % 13);
        switch (Change)
        {
            case CardChange.CopyCard: return other.RunCopy();
            case CardChange.CopySuit: return card.RunCopy() with { Suit = other.Suit };
            case CardChange.CopyRank:
            case CardChange.SwapRanks: rank = other.Rank; break;
            case CardChange.Reroll: rank = Rank.Two + ((offset + Random.Shared.Next(1, 13)) % 13); break;
            case CardChange.Royal:
                do { rank = Rank.Jack + Random.Shared.Next(3); } while (rank == card.Rank);
                break;
            case CardChange.Ace: rank = Rank.Ace; break;
        }
        var slots = Effect == Enhancement.None ? card.Enhancements : card.Enhancements.Apply(Effect, replacement);
        return new(rank, Target ?? card.Suit, slots, Mark == Rune.None ? card.Rune : Mark, card.Essence);
    }
}
