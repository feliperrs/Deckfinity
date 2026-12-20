using System;
using System.Collections.Generic;

public static class Campaign
{
    public const int BattlesPerWorld = 4;
    public const int PortraitCount = 3;
    public const int NodesPerWorld = 8;

    public record Encounter(Enemy Opponent, int Portrait);

    private static readonly int[] Stages = { 1, 1, 2, 2, 2, 3, 3, 4 };
    private static readonly int[] DefaultNodes = { 0, 3, 5, 7 };
    private static readonly int[] StartNodes = { 0, 1 };
    private static readonly int[][] Connections =
    {
        new[] { 2, 3 }, new[] { 3, 4 },
        new[] { 5 }, new[] { 5, 6 }, new[] { 6 },
        new[] { 7 }, new[] { 7 }, Array.Empty<int>()
    };

    // Reuse the existing enemies and artwork until the enemy roster is expanded.
    private static readonly Encounter[][] Worlds =
    {
        ExpandWorld(new Encounter[]
        {
            new(new("Slime", "Normal", 300, Passive.DamageResistance), 0),
            new(new("Goblin", "Normal", 500, Passive.FewerDiscards), 1),
            new(new("Goblin", "Elite", 650, Passive.FewerDiscards), 1),
            new(new("Skeleton King", "Boss", 800, Passive.LowerMultiplier), 2)
        }),
        ExpandWorld(new Encounter[]
        {
            new(new("Slime", "Normal", 1000, Passive.DamageResistance), 0),
            new(new("Goblin", "Normal", 1250, Passive.FewerDiscards), 1),
            new(new("Slime", "Elite", 1600, Passive.DamageResistance), 0),
            new(new("Skeleton King", "Boss", 2000, Passive.LowerMultiplier), 2)
        }),
        ExpandWorld(new Encounter[]
        {
            new(new("Goblin", "Normal", 2500, Passive.FewerDiscards), 1),
            new(new("Slime", "Normal", 3200, Passive.DamageResistance), 0),
            new(new("Goblin", "Elite", 4000, Passive.FewerDiscards), 1),
            new(new("Skeleton King", "Boss", 5000, Passive.LowerMultiplier), 2)
        })
    };

    private static Encounter Alternative(Encounter original) =>
        original.Opponent.Name == "Slime"
            ? new(new("Goblin", original.Opponent.Category, original.Opponent.MaxHp, Passive.FewerDiscards), 1)
            : new(new("Slime", original.Opponent.Category, original.Opponent.MaxHp, Passive.DamageResistance), 0);

    private static Encounter[] ExpandWorld(Encounter[] original) => new[]
    {
        original[0], Alternative(original[0]),
        Alternative(original[1]), original[1], Alternative(original[1]),
        original[2], Alternative(original[2]), original[3]
    };

    public static int WorldCount => Worlds.Length;
    public static int BattleCount => WorldCount * BattlesPerWorld;
    public static int WorldNumber(int battle) => (battle - 1) / BattlesPerWorld + 1;
    public static int BattleInWorld(int battle) => (battle - 1) % BattlesPerWorld + 1;

    public static int StageOf(int node) => Stages[node];
    public static int DefaultNodeAt(int battle) => DefaultNodes[BattleInWorld(battle) - 1];
    public static Encounter EncounterAt(int world, int node) => Worlds[world - 1][node];
    public static IReadOnlyList<int> ConnectionsFrom(int node) => Connections[node];
    public static IReadOnlyList<int> AvailableNodes(int battle, int previousNode) =>
        BattleInWorld(battle) == 1 ? StartNodes : ConnectionsFrom(previousNode);

    public static Enemy OpponentAt(int battle) => EncounterAt(WorldNumber(battle), DefaultNodeAt(battle)).Opponent;
    public static int PortraitAt(int battle) => EncounterAt(WorldNumber(battle), DefaultNodeAt(battle)).Portrait;
}
