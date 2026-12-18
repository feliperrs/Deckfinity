public readonly record struct CardSpell(int Limit, Suit? Target = null, int Steps = 0, bool Duplicates = false)
{
    public bool Destroys => !Duplicates && Target == null && Steps == 0;

    public string Description
    {
        get
        {
            if (Duplicates) return "Copy 1 card into the draw\npile for this run.";
            string cards = Limit == 1 ? "1 card" : $"1–{Limit} cards";
            if (Destroys) return $"Destroy {cards}\nfor this run.";
            if (Target != null) return $"Turn {cards} into\n{Target} for this run.";
            return $"{cards} · Rank +{Steps}\nfor this run (A → 2).";
        }
    }

    public PlayingCard Transform(Card card)
    {
        if (Destroys || Duplicates) throw new System.InvalidOperationException();
        int offset = card.Rank - Rank.Two;
        var rank = Rank.Two + ((offset + Steps) % 13);
        return new(rank, Target ?? card.Suit);
    }
}
