public readonly record struct CardSpell(int Limit, Suit? Target = null, int Steps = 0, bool Duplicates = false,
    Enhancement Effect = Enhancement.None, Rune Mark = Rune.None)
{
    public bool Destroys => Mark == Rune.None && Effect == Enhancement.None && !Duplicates && Target == null && Steps == 0;

    public bool NeedsReplacement(Card card) => Mark != Rune.None ? card.Rune != Rune.None
        : Effect != Enhancement.None && card.Enhancements.Full;

    public string Description
    {
        get
        {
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
            return $"{cards} · Rank +{Steps}\nfor this run (A → 2).";
        }
    }

    public PlayingCard Transform(Card card, int? replacement = null)
    {
        if (Destroys || Duplicates) throw new System.InvalidOperationException();
        int offset = card.Rank - Rank.Two;
        var rank = Rank.Two + ((offset + Steps) % 13);
        var slots = Effect == Enhancement.None ? card.Enhancements : card.Enhancements.Apply(Effect, replacement);
        return new(rank, Target ?? card.Suit, slots, Mark == Rune.None ? card.Rune : Mark, card.Essence);
    }
}
