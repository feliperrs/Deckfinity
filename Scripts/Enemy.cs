using System;

public enum Passive
{
    DamageResistance, FewerDiscards, LowerMultiplier,
    FirstAttackResistance, SmallPlayResistance, SingleScoringCardResistance, FewerPlays,
    RepeatDamageResistance, LowCombinationResistance, EarlyMultiplierPenalty, FullHandResistance,
    ReducedHandBonus, ReducedCardPoints, HighHealthResistance, RepeatMultiplierPenalty,
    MultiplierResistance, FlushResistance, TwoFewerDiscards, BeforeDiscardResistance,
    ShortHandResistance, LastPlayResistance, GreaterDamageResistance, HighHealthMultiplierPenalty,
    VoidPhases
}

public readonly record struct EnemyHit(decimal CardPoints, decimal HandBonus, decimal Multiplier, decimal Damage)
{
    public System.Numerics.BigInteger? ExactDamage { get; init; }
    public System.Numerics.BigInteger DamageAmount => ExactDamage ?? new System.Numerics.BigInteger(Damage);
}

public record Enemy(string Name, string Category, int MaxHp, Passive Ability)
{
    public string ModelName { get; init; }
    public System.Numerics.BigInteger? ExtendedHealth { get; init; }
    public System.Numerics.BigInteger Health => ExtendedHealth ?? MaxHp;

    public string Description => Ability switch
    {
        Passive.DamageResistance => "Reduces damage by 10% (rounded down).",
        Passive.FewerDiscards => "One fewer discard this battle.",
        Passive.LowerMultiplier => "Reduces the multiplier by 1 (minimum ×1).",
        Passive.FirstAttackResistance => "Reduces damage from the first attack by 15%.",
        Passive.SmallPlayResistance => "Reduces damage by 15% when playing 1 or 2 cards.",
        Passive.SingleScoringCardResistance => "Reduces damage by 15% when exactly 1 card scores.",
        Passive.FewerPlays => "One fewer play this battle (minimum 1).",
        Passive.RepeatDamageResistance => "Reduces damage by 20% if the previous combination is repeated.",
        Passive.LowCombinationResistance => "Reduces High Card and Pair damage by 20%.",
        Passive.EarlyMultiplierPenalty => "Reduces the multiplier by 1 on the first 2 attacks (min ×1).",
        Passive.FullHandResistance => "Reduces damage by 20% when playing 5 cards.",
        Passive.ReducedHandBonus => "Reduces final Hand Bonus by 20%.",
        Passive.ReducedCardPoints => "Reduces final Card Points by 20%.",
        Passive.HighHealthResistance => "Reduces damage by 20% while above 50% HP.",
        Passive.RepeatMultiplierPenalty => "Repeating the previous combination reduces the multiplier by 2 (min ×1).",
        Passive.MultiplierResistance => "Reduces the final multiplier by 20% (minimum ×1).",
        Passive.FlushResistance => "Reduces Flush, Straight Flush and Royal Flush damage by 25%.",
        Passive.TwoFewerDiscards => "Two fewer discards this battle.",
        Passive.BeforeDiscardResistance => "Reduces damage by 25% until your first discard.",
        Passive.ShortHandResistance => "Reduces damage by 25% when playing up to 3 cards.",
        Passive.LastPlayResistance => "Reduces damage by 25% when you have exactly 1 play left.",
        Passive.GreaterDamageResistance => "Reduces all damage received by 25%.",
        Passive.HighHealthMultiplierPenalty => "Above 50% HP, reduces the multiplier by 2 (minimum ×1).",
        Passive.VoidPhases => "Above 50% HP: 20% less damage. At 50% HP or lower: −2 multiplier (min ×1).",
        _ => throw new InvalidOperationException()
    };

    public int PlayLimit(int upgradedLimit) =>
        Math.Max(1, upgradedLimit - (Ability == Passive.FewerPlays ? 1 : 0));

    public int DiscardLimit(int upgradedLimit) =>
        Math.Max(0, upgradedLimit - (Ability switch
        {
            Passive.FewerDiscards => 1,
            Passive.TwoFewerDiscards => 2,
            _ => 0
        }));

    public (decimal Multiplier, decimal Damage) Resolve(ScorePreview hand)
    {
        var hit = Resolve(hand, default, 0, 0);
        return (hit.Multiplier, hit.Damage);
    }

    public EnemyHit Resolve(ScorePreview hand, BattleContext battle, int playedCount, int scoringCount,
        decimal damageBonus = 0, decimal shieldResistance = 0)
    {
        if (hand.Multiplier == 0)
            return default;

        shieldResistance = Math.Clamp(shieldResistance, 0m, 1m);
        bool repeated = battle.PreviousCombination != null && battle.PreviousCombination == hand.Combination;
        bool highHealth = 2 * (Health - battle.DamageDealt) > Health;
        decimal reducedFactor = Math.Min(1, 0.8m + shieldResistance);
        decimal flatPenalty = 1m - shieldResistance;
        decimal cardPoints = Ability == Passive.ReducedCardPoints ? hand.CardPoints * reducedFactor : hand.CardPoints;
        decimal handBonus = Ability == Passive.ReducedHandBonus ? hand.HandBonus * reducedFactor : hand.HandBonus;
        decimal multiplier = hand.Multiplier;
        multiplier = Ability switch
        {
            Passive.LowerMultiplier => Math.Max(1, multiplier - flatPenalty),
            Passive.EarlyMultiplierPenalty when battle.PreviousPlays < 2 => Math.Max(1, multiplier - flatPenalty),
            Passive.RepeatMultiplierPenalty when repeated => Math.Max(1, multiplier - 2 * flatPenalty),
            Passive.MultiplierResistance => Math.Max(1, multiplier * reducedFactor),
            Passive.HighHealthMultiplierPenalty when highHealth => Math.Max(1, multiplier - 2 * flatPenalty),
            Passive.VoidPhases when !highHealth => Math.Max(1, multiplier - 2 * flatPenalty),
            _ => multiplier
        };
        decimal factor = Ability switch
        {
            Passive.DamageResistance => 0.9m,
            Passive.FirstAttackResistance when battle.PreviousPlays == 0 => 0.85m,
            Passive.SmallPlayResistance when playedCount is 1 or 2 => 0.85m,
            Passive.SingleScoringCardResistance when scoringCount == 1 => 0.85m,
            Passive.RepeatDamageResistance when repeated => 0.8m,
            Passive.LowCombinationResistance when hand.Combination is "High Card" or "Pair" => 0.8m,
            Passive.FullHandResistance when playedCount == 5 => 0.8m,
            Passive.HighHealthResistance when highHealth => 0.8m,
            Passive.FlushResistance when hand.Combination is "Flush" or "Straight Flush" or "Royal Flush" => 0.75m,
            Passive.BeforeDiscardResistance when !battle.HasDiscarded => 0.75m,
            Passive.ShortHandResistance when playedCount is >= 1 and <= 3 => 0.75m,
            Passive.LastPlayResistance when battle.PlaysRemaining == 1 => 0.75m,
            Passive.GreaterDamageResistance => 0.75m,
            Passive.VoidPhases when highHealth => 0.8m,
            _ => 1m
        };
        if (factor < 1) factor = Math.Min(1, factor + shieldResistance);
        decimal damage = ScoreMath.Multiply(ScoreMath.Add(cardPoints, handBonus), multiplier);
        damage = ScoreMath.Multiply(damage, ScoreMath.Add(1, damageBonus));
        damage = ScoreMath.Multiply(damage, hand.DeckFactor);
        damage = ScoreMath.Multiply(damage, hand.PlayerFactor);
        return new EnemyHit(cardPoints, handBonus, multiplier, decimal.Truncate(ScoreMath.Multiply(damage, factor)))
        {
            ExactDamage = hand.EndlessFactors == null ? null : EndlessCampaign.Damage(cardPoints, handBonus,
                multiplier, hand.EndlessFactors, ScoreMath.Add(1, damageBonus), factor)
        };
    }
}
