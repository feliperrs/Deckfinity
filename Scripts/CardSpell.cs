public readonly record struct CardSpell(int Limit, Suit? Target = null, int Steps = 0)
{
    public bool Destroys => Target == null && Steps == 0;

    public string Description
    {
        get
        {
            string cards = Limit == 1 ? "1 card" : $"1–{Limit} cards";
            if (Destroys) return $"Destroy {cards}\nfor this run.";
            if (Target != null) return $"Turn {cards} into\n{Target} for this run.";
            return $"{cards} · Rank +{Steps}\nfor this run (A → 2).";
        }
    }

    public PlayingCard Transform(Card card)
    {
        if (Destroys) throw new System.InvalidOperationException();
        int offset = card.Rank - Rank.Two;
        var rank = Rank.Two + ((offset + Steps) % 13);
        return new(rank, Target ?? card.Suit);
    }
}
