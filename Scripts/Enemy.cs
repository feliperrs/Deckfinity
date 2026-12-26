using System;

public enum Passive
{
    DamageResistance, FewerDiscards, LowerMultiplier,
    FirstAttackResistance, SmallPlayResistance, SingleScoringCardResistance, FewerPlays,
    RepeatDamageResistance, LowCombinationResistance, EarlyMultiplierPenalty, FullHandResistance,
    ReducedHandBonus, ReducedCardPoints, HighHealthResistance, RepeatMultiplierPenalty,
    MultiplierResistance, FlushResistance, TwoFewerDiscards, BeforeDiscardResistance,
    ShortHandResistance, LastPlayResistance, GreaterDamageResistance, HighHealthMultiplierPenalty,
    VoidPhases,
    PairWard, TwoPairWard, TripleWard, StraightWard, PrecisionWard, CrowdedDefense, LateDefense, DiscardPressure,
    AlternatingShield, DiscardRetaliation, FullHouseWard, LastStandGuard, MultiplierLock, DiminishingReturns, RoyalDefense, OpeningWall,
    TriplePhase, TwinGuard, ChronoLock, BloodFury, FortifiedCrown, ArcaneInversion, AdaptiveArmor, EnduranceTyrant
}

public readonly record struct EnemyHit(decimal CardPoints, decimal HandBonus, decimal Multiplier, decimal Damage)
{
    public System.Numerics.BigInteger? ExactDamage { get; init; }
    internal decimal PassiveDamageFactor { get; init; }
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
        Passive.PairWard => "Reduces Pair damage by 15%.",
        Passive.TwoPairWard => "Reduces Two Pair damage by 15%.",
        Passive.TripleWard => "Reduces Three of a Kind damage by 15%.",
        Passive.StraightWard => "Reduces Straight damage by 20%.",
        Passive.PrecisionWard => "Reduces damage by 15% when exactly 3 cards are played.",
        Passive.CrowdedDefense => "Reduces damage by 15% when at least 4 cards score.",
        Passive.LateDefense => "Reduces damage by 15% from the third attack onward.",
        Passive.DiscardPressure => "Reduces damage by 15% while at least 2 discards remain.",
        Passive.AlternatingShield => "Reduces damage by 25% on odd-numbered attacks.",
        Passive.DiscardRetaliation => "Reduces damage by 25% after the first discard.",
        Passive.FullHouseWard => "Reduces Full House damage by 30%.",
        Passive.LastStandGuard => "Reduces damage by 25% below 50% HP.",
        Passive.MultiplierLock => "Reduces the multiplier by 25% when 5 cards score (minimum ×1).",
        Passive.DiminishingReturns => "Reduces damage by 5% per previous attack, up to 30%.",
        Passive.RoyalDefense => "Reduces Straight Flush and Royal Flush damage by 30%.",
        Passive.OpeningWall => "Reduces damage from the first 2 attacks by 30%.",
        Passive.TriplePhase => "Above 75% HP: 30% less damage. Above 25% through 75%: −2 Mult (minimum ×1). At 25% or lower: −35% Card Points.",
        Passive.TwinGuard => "Odd attacks: 30% less damage. Even attacks: −2 multiplier (minimum ×1).",
        Passive.ChronoLock => "Reduces damage from every third attack by 35%.",
        Passive.BloodFury => "Reduces damage by 40% below 25% HP.",
        Passive.FortifiedCrown => "Above 50% HP: 25% less damage and −1 multiplier (minimum ×1).",
        Passive.ArcaneInversion => "Before first discard: −20% Hand Bonus. After a discard: −2 multiplier (minimum ×1).",
        Passive.AdaptiveArmor => "Reduces damage by 35% if the previous combination is repeated.",
        Passive.EnduranceTyrant => "Reduces damage by 30% on the first attack or when exactly 1 play remains.",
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
        var remaining = Health - battle.DamageDealt;
        bool highHealth = 2 * remaining > Health;
        bool belowHalf = 2 * remaining < Health;
        bool aboveThreeQuarters = 4 * remaining > 3 * Health;
        bool aboveQuarter = 4 * remaining > Health;
        bool belowQuarter = 4 * remaining < Health;
        bool oddAttack = battle.PreviousPlays % 2 == 0;
        decimal reducedFactor = Math.Min(1, 0.8m + shieldResistance);
        decimal flatPenalty = 1m - shieldResistance;
        decimal cardPoints = Ability == Passive.ReducedCardPoints ? hand.CardPoints * reducedFactor : hand.CardPoints;
        if (Ability == Passive.TriplePhase && !aboveQuarter)
            cardPoints = hand.CardPoints * Math.Min(1m, 0.65m + shieldResistance);
        decimal handBonus = Ability == Passive.ReducedHandBonus || Ability == Passive.ArcaneInversion && !battle.HasDiscarded
            ? hand.HandBonus * reducedFactor : hand.HandBonus;
        decimal multiplier = hand.Multiplier;
        multiplier = Ability switch
        {
            Passive.LowerMultiplier => Math.Max(1, multiplier - flatPenalty),
            Passive.EarlyMultiplierPenalty when battle.PreviousPlays < 2 => Math.Max(1, multiplier - flatPenalty),
            Passive.RepeatMultiplierPenalty when repeated => Math.Max(1, multiplier - 2 * flatPenalty),
            Passive.MultiplierResistance => Math.Max(1, multiplier * reducedFactor),
            Passive.HighHealthMultiplierPenalty when highHealth => Math.Max(1, multiplier - 2 * flatPenalty),
            Passive.VoidPhases when !highHealth => Math.Max(1, multiplier - 2 * flatPenalty),
            Passive.MultiplierLock when scoringCount == 5 => Math.Max(1, multiplier * Math.Min(1m, 0.75m + shieldResistance)),
            Passive.TriplePhase when !aboveThreeQuarters && aboveQuarter => Math.Max(1, multiplier - 2 * flatPenalty),
            Passive.TwinGuard when !oddAttack => Math.Max(1, multiplier - 2 * flatPenalty),
            Passive.FortifiedCrown when highHealth => Math.Max(1, multiplier - flatPenalty),
            Passive.ArcaneInversion when battle.HasDiscarded => Math.Max(1, multiplier - 2 * flatPenalty),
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
            Passive.PairWard when hand.Combination == "Pair" => 0.85m,
            Passive.TwoPairWard when hand.Combination == "Two Pair" => 0.85m,
            Passive.TripleWard when hand.Combination == "Three of a Kind" => 0.85m,
            Passive.StraightWard when hand.Combination == "Straight" => 0.8m,
            Passive.PrecisionWard when playedCount == 3 => 0.85m,
            Passive.CrowdedDefense when scoringCount >= 4 => 0.85m,
            Passive.LateDefense when battle.PreviousPlays >= 2 => 0.85m,
            Passive.DiscardPressure when battle.DiscardsRemaining >= 2 => 0.85m,
            Passive.AlternatingShield when oddAttack => 0.75m,
            Passive.DiscardRetaliation when battle.HasDiscarded => 0.75m,
            Passive.FullHouseWard when hand.Combination == "Full House" => 0.7m,
            Passive.LastStandGuard when belowHalf => 0.75m,
            Passive.DiminishingReturns => 1m - 0.05m * Math.Clamp(battle.PreviousPlays, 0, 6),
            Passive.RoyalDefense when hand.Combination is "Straight Flush" or "Royal Flush" => 0.7m,
            Passive.OpeningWall when battle.PreviousPlays < 2 => 0.7m,
            Passive.TriplePhase when aboveThreeQuarters => 0.7m,
            Passive.TwinGuard when oddAttack => 0.7m,
            Passive.ChronoLock when battle.PreviousPlays % 3 == 2 => 0.65m,
            Passive.BloodFury when belowQuarter => 0.6m,
            Passive.FortifiedCrown when highHealth => 0.75m,
            Passive.AdaptiveArmor when repeated => 0.65m,
            Passive.EnduranceTyrant when battle.PreviousPlays == 0 || battle.PlaysRemaining == 1 => 0.7m,
            _ => 1m
        };
        if (factor < 1) factor = Math.Min(1, factor + shieldResistance);
        decimal damage = ScoreMath.Multiply(ScoreMath.Add(cardPoints, handBonus), multiplier);
        damage = ScoreMath.Multiply(damage, ScoreMath.Add(1, damageBonus));
        damage = ScoreMath.Multiply(damage, hand.DeckFactor);
        damage = ScoreMath.Multiply(damage, hand.PlayerFactor);
        return new EnemyHit(cardPoints, handBonus, multiplier, decimal.Truncate(ScoreMath.Multiply(damage, factor)))
        {
            PassiveDamageFactor = factor,
            ExactDamage = hand.EndlessFactors == null ? null : EndlessCampaign.Damage(cardPoints, handBonus,
                multiplier, hand.EndlessFactors, ScoreMath.Add(1, damageBonus), factor)
        };
    }
}
