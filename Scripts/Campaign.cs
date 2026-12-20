public static class Campaign
{
    public const int BattlesPerWorld = 4;
    public const int PortraitCount = 3;

    private record Encounter(Enemy Opponent, int Portrait);

    // Reuse the existing enemies and artwork until the enemy roster is expanded.
    private static readonly Encounter[][] Worlds =
    {
        new Encounter[]
        {
            new(new("Slime", "Normal", 300, Passive.DamageResistance), 0),
            new(new("Goblin", "Normal", 500, Passive.FewerDiscards), 1),
            new(new("Goblin", "Elite", 650, Passive.FewerDiscards), 1),
            new(new("Skeleton King", "Boss", 800, Passive.LowerMultiplier), 2)
        },
        new Encounter[]
        {
            new(new("Slime", "Normal", 1000, Passive.DamageResistance), 0),
            new(new("Goblin", "Normal", 1250, Passive.FewerDiscards), 1),
            new(new("Slime", "Elite", 1600, Passive.DamageResistance), 0),
            new(new("Skeleton King", "Boss", 2000, Passive.LowerMultiplier), 2)
        },
        new Encounter[]
        {
            new(new("Goblin", "Normal", 2500, Passive.FewerDiscards), 1),
            new(new("Slime", "Normal", 3200, Passive.DamageResistance), 0),
            new(new("Goblin", "Elite", 4000, Passive.FewerDiscards), 1),
            new(new("Skeleton King", "Boss", 5000, Passive.LowerMultiplier), 2)
        }
    };

    public static int WorldCount => Worlds.Length;
    public static int BattleCount => WorldCount * BattlesPerWorld;
    public static int WorldNumber(int battle) => (battle - 1) / BattlesPerWorld + 1;
    public static int BattleInWorld(int battle) => (battle - 1) % BattlesPerWorld + 1;

    private static Encounter At(int battle) => Worlds[WorldNumber(battle) - 1][BattleInWorld(battle) - 1];
    public static Enemy OpponentAt(int battle) => At(battle).Opponent;
    public static int PortraitAt(int battle) => At(battle).Portrait;
}
