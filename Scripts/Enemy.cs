using System;

public enum Passive
{
    DamageResistance, FewerDiscards, LowerMultiplier
}

public record Enemy(string Name, string Category, int MaxHp, Passive Ability)
{
    public string Description => Ability switch
    {
        Passive.DamageResistance => "Reduces damage by 10% (rounded down).",
        Passive.FewerDiscards => "One fewer discard this battle.",
        Passive.LowerMultiplier => "Reduces the multiplier by 1 (minimum ×1).",
        _ => throw new InvalidOperationException()
    };

    public int DiscardLimit(int upgradedLimit) =>
        Ability == Passive.FewerDiscards ? Math.Max(0, upgradedLimit - 1) : upgradedLimit;

    public (decimal Multiplier, decimal Damage) Resolve(ScorePreview hand)
    {
        if (hand.Multiplier == 0)
            return (0, 0);

        decimal multiplier = Ability == Passive.LowerMultiplier
            ? Math.Max(1, hand.Multiplier - 1) : hand.Multiplier;
        decimal damage = (hand.CardPoints + hand.HandBonus) * multiplier;
        if (Ability == Passive.DamageResistance)
            damage = damage * 9 / 10;
        return (multiplier, decimal.Truncate(damage));
    }
}
